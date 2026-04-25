namespace XAMLViber.Transport;

using System.IO.Pipes;
using System.Text;

#pragma warning disable CS8425 // Async-iterator has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute
#pragma warning disable CS1626 // Cannot yield in a try block with a catch clause
#pragma warning disable IDE0007 // Use implicit type
#pragma warning disable CA1416 // Platform compatibility checks
#pragma warning disable CA1835 // Use preferred Stream overloads
#pragma warning disable CA1513 // Use ObjectDisposedException.ThrowIf

public sealed class NamedPipeTransport : ITransport
{
    private readonly string _pipeName;
    private readonly AuthToken _token;
    private NamedPipeClientStream? _pipe;
    private TransportState _state = TransportState.Disconnected;
    private readonly object _stateLock = new();
    private bool _disposed;

    public NamedPipeTransport(string pipeName, AuthToken token)
    {
        _pipeName = pipeName ?? throw new ArgumentNullException(nameof(pipeName));
        _token = token;
    }

    public TransportState State
    {
        get
        {
            lock (_stateLock)
            {
                return _state;
            }
        }
    }

    public event EventHandler<TransportStateChangedEventArgs>? StateChanged;

    public async Task SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(NamedPipeTransport));
        }

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        if (_pipe == null || !_pipe.IsConnected)
        {
            throw new InvalidOperationException("Pipe is not connected.");
        }

        var framed = MessageFraming.Frame(payload.Span);
        var framedArray = framed.ToArray();
        await _pipe.WriteAsync(framedArray, 0, framedArray.Length, cancellationToken).ConfigureAwait(false);
        await _pipe.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(NamedPipeTransport));
        }

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        if (_pipe == null || !_pipe.IsConnected)
        {
            throw new InvalidOperationException("Pipe is not connected.");
        }

        var buffer = new byte[1024 * 64];
        var accumulated = new List<byte>(1024 * 64);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                int bytesRead = 0;

                try
                {
                    bytesRead = await _pipe.ReadAsync(buffer, 0, buffer.Length, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (bytesRead == 0)
                {
                    break;
                }

                for (int i = 0; i < bytesRead; i++)
                {
                    accumulated.Add(buffer[i]);
                }

                // Try to read frames from accumulated buffer
                while (true)
                {
                    var accumulatedArray = accumulated.ToArray();
                    if (!MessageFraming.TryReadFrame(accumulatedArray, out var payload, out var consumed))
                    {
                        break;
                    }

                    yield return payload;
                    accumulated.RemoveRange(0, consumed);
                }
            }
        }
        finally
        {
            SetState(TransportState.Closed, null);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_pipe != null)
        {
            if (_pipe.IsConnected)
            {
                try
                {
                    _pipe.Close();
                }
                catch { }
            }

            _pipe.Dispose();
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        lock (_stateLock)
        {
            if (_state == TransportState.Connected)
            {
                return;
            }
        }

        SetState(TransportState.Connecting, null);

        try
        {
            _pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            await _pipe.ConnectAsync(linkedCts.Token).ConfigureAwait(false);

            // Handshake: write "XVIB1\n<token>\n" as a framed message
            var handshakeMessage = Encoding.UTF8.GetBytes($"XVIB1\n{_token.Value}\n");
            var framedHandshake = MessageFraming.Frame(handshakeMessage);
            var framedArray = framedHandshake.ToArray();
            await _pipe.WriteAsync(framedArray, 0, framedArray.Length, linkedCts.Token).ConfigureAwait(false);
            await _pipe.FlushAsync(linkedCts.Token).ConfigureAwait(false);

            // Read handshake response: expect framed "OK\n"
            var responseBuffer = new byte[1024];
            int bytesRead = await _pipe.ReadAsync(responseBuffer, 0, responseBuffer.Length, linkedCts.Token)
                .ConfigureAwait(false);

            var responsePart = new byte[bytesRead];
            System.Array.Copy(responseBuffer, 0, responsePart, 0, bytesRead);
            if (!MessageFraming.TryReadFrame(responsePart, out var responsePayload, out _))
            {
                throw new InvalidOperationException("Incomplete handshake response");
            }

            var responseText = Encoding.UTF8.GetString(responsePayload.ToArray()).Trim();
            if (responseText != "OK")
            {
                throw new InvalidOperationException("Invalid handshake response from server");
            }

            SetState(TransportState.Connected, null);
        }
        catch (OperationCanceledException ex)
        {
            SetState(TransportState.Faulted, new TimeoutException("Connection timeout", ex));
            throw new TimeoutException("Named pipe connection timeout (5 seconds)", ex);
        }
        catch (Exception ex)
        {
            SetState(TransportState.Faulted, ex);
            throw;
        }
    }

    private void SetState(TransportState newState, Exception? exception)
    {
        lock (_stateLock)
        {
            if (_state == newState)
            {
                return;
            }

            var previous = _state;
            _state = newState;

            StateChanged?.Invoke(this, new TransportStateChangedEventArgs
            {
                Previous = previous,
                Current = newState,
                Exception = exception,
            });
        }
    }
}

public sealed class NamedPipeTransportServer : ITransportServer
{
    private readonly string _pipeName;
    private readonly AuthToken _token;
    private bool _started;
    private bool _disposed;

    public NamedPipeTransportServer(string pipeName, AuthToken token)
    {
        _pipeName = pipeName ?? throw new ArgumentNullException(nameof(pipeName));
        _token = token;
        Endpoint = new Uri($"namedpipe://./pipe/{_pipeName}");
    }

    public Uri Endpoint { get; }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _started = true;
        await Task.CompletedTask.ConfigureAwait(false);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _started = false;
        await Task.CompletedTask.ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ITransport> AcceptAsync(CancellationToken cancellationToken = default)
    {
        if (!_started)
        {
            throw new InvalidOperationException("Server not started");
        }

        while (!cancellationToken.IsCancellationRequested && !_disposed)
        {
            NamedPipeServerStream? pipeServer = null;
            ITransport? transport = null;

            try
            {
                pipeServer = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await pipeServer.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);

                // Read handshake: expect framed "XVIB1\n<token>\n"
                var handshakeBuffer = new byte[1024];
                int bytesRead = await pipeServer.ReadAsync(handshakeBuffer, 0, handshakeBuffer.Length, cancellationToken)
                    .ConfigureAwait(false);

                var handshakePart = new byte[bytesRead];
                System.Array.Copy(handshakeBuffer, 0, handshakePart, 0, bytesRead);
                if (!MessageFraming.TryReadFrame(handshakePart, out var handshakePayload, out _))
                {
                    pipeServer.Close();
                    pipeServer = null;
                }
                else
                {
                    var handshakeText = Encoding.UTF8.GetString(handshakePayload.ToArray()).Trim();
                    var expectedHandshake = $"XVIB1\n{_token.Value}";

                    if (handshakeText == expectedHandshake)
                    {
                        // Send response: framed "OK\n"
                        var responseMessage = Encoding.UTF8.GetBytes("OK\n");
                        var framedResponse = MessageFraming.Frame(responseMessage);
                        var framedArray = framedResponse.ToArray();
                        await pipeServer.WriteAsync(framedArray, 0, framedArray.Length, cancellationToken).ConfigureAwait(false);
                        await pipeServer.FlushAsync(cancellationToken).ConfigureAwait(false);

                        // Create a wrapped transport
                        transport = new NamedPipeServerTransport(pipeServer);
                        pipeServer = null; // Transfer ownership to transport
                    }
                    else
                    {
                        pipeServer.Close();
                        pipeServer = null;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                pipeServer?.Close();
                break;
            }
            catch
            {
                pipeServer?.Close();
            }

            // Yield outside try/catch
            if (transport != null)
            {
                yield return transport;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await StopAsync().ConfigureAwait(false);
    }
}

/// <summary>
/// Internal sealed transport wrapping a server-side named pipe connection.
/// </summary>
internal sealed class NamedPipeServerTransport : ITransport
{
    private readonly NamedPipeServerStream _pipe;
    private TransportState _state = TransportState.Connected;
    private readonly object _stateLock = new();

    public NamedPipeServerTransport(NamedPipeServerStream pipe)
    {
        _pipe = pipe ?? throw new ArgumentNullException(nameof(pipe));
    }

    public TransportState State
    {
        get
        {
            lock (_stateLock)
            {
                return _state;
            }
        }
    }

    public event EventHandler<TransportStateChangedEventArgs>? StateChanged;

    public async Task SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
    {
        var framed = MessageFraming.Frame(payload.Span);
        var framedArray = framed.ToArray();
        await _pipe.WriteAsync(framedArray, 0, framedArray.Length, cancellationToken).ConfigureAwait(false);
        await _pipe.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        SetState(TransportState.Connected, null);

        var buffer = new byte[1024 * 64];
        var accumulated = new List<byte>(1024 * 64);
        var items = new List<ReadOnlyMemory<byte>>();
        bool shouldClose = false;

        while (!cancellationToken.IsCancellationRequested && !shouldClose)
        {
            int bytesRead = 0;

            try
            {
                bytesRead = await _pipe.ReadAsync(buffer, 0, buffer.Length, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                shouldClose = true;
                break;
            }
            catch
            {
                shouldClose = true;
                break;
            }

            if (bytesRead == 0)
            {
                shouldClose = true;
                break;
            }

            for (int i = 0; i < bytesRead; i++)
            {
                accumulated.Add(buffer[i]);
            }

            // Try to read frames from accumulated buffer
            while (true)
            {
                var accumulatedArray = accumulated.ToArray();
                if (!MessageFraming.TryReadFrame(accumulatedArray, out var payload, out var consumed))
                {
                    break;
                }

                items.Add(payload);
                accumulated.RemoveRange(0, consumed);
            }

            // Yield items outside try block
            foreach (var item in items)
            {
                yield return item;
            }
            items.Clear();
        }

        SetState(TransportState.Closed, null);
        _pipe.Close();
    }

    public async ValueTask DisposeAsync()
    {
        _pipe.Dispose();
        await Task.CompletedTask.ConfigureAwait(false);
    }

    private void SetState(TransportState newState, Exception? exception)
    {
        lock (_stateLock)
        {
            if (_state == newState)
            {
                return;
            }

            var previous = _state;
            _state = newState;

            StateChanged?.Invoke(this, new TransportStateChangedEventArgs
            {
                Previous = previous,
                Current = newState,
                Exception = exception,
            });
        }
    }
}

#pragma warning restore CS8425
#pragma warning restore CS1626
