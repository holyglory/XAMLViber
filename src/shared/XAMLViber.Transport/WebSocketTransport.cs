namespace XAMLViber.Transport;

using System.Net;
using System.Net.WebSockets;

#pragma warning disable CS8425 // Async-iterator has one or more parameters of type 'CancellationToken' but none of them is decorated with the 'EnumeratorCancellation' attribute

public sealed class WebSocketTransport : ITransport
{
    private readonly Uri _endpoint;
    private readonly AuthToken _token;
    private ClientWebSocket? _webSocket;
    private TransportState _state = TransportState.Disconnected;
    private readonly object _stateLock = new();

    public WebSocketTransport(Uri endpoint, AuthToken token)
    {
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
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
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        if (_webSocket == null)
        {
            throw new InvalidOperationException("WebSocket is not connected.");
        }

        var array = payload.ToArray();
        await _webSocket.SendAsync(new ArraySegment<byte>(array), WebSocketMessageType.Binary, endOfMessage: true, cancellationToken)
            .ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        if (_webSocket == null)
        {
            throw new InvalidOperationException("WebSocket is not connected.");
        }

        var buffer = new byte[1024 * 64];

        try
        {
            while (true)
            {
                var result = await _webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), cancellationToken)
                    .ConfigureAwait(false);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    SetState(TransportState.Closed, null);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Binary && result.Count > 0)
                {
                    var payload = buffer.AsMemory(0, result.Count);
                    if (result.EndOfMessage)
                    {
                        yield return payload;
                    }
                }
            }
        }
        finally
        {
            if (_webSocket != null && _webSocket.State != WebSocketState.Closed)
            {
                try
                {
                    await _webSocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None)
                        .ConfigureAwait(false);
                }
                catch { }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_webSocket != null)
        {
            try
            {
                if (_webSocket?.State == WebSocketState.Open)
                {
                    await _webSocket!.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Disposed", CancellationToken.None)
                        .ConfigureAwait(false);
                }
            }
            catch { }
            finally
            {
                _webSocket?.Dispose();
            }
        }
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
            _webSocket = new ClientWebSocket();
            _webSocket.Options.SetRequestHeader("Authorization", $"Bearer {_token.Value}");

            await _webSocket.ConnectAsync(_endpoint, cancellationToken).ConfigureAwait(false);

            SetState(TransportState.Connected, null);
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

public sealed class WebSocketTransportServer : ITransportServer
{
    private readonly Uri _endpoint;
    private readonly AuthToken _token;
    private HttpListener? _listener;

    public WebSocketTransportServer(Uri endpoint, AuthToken token)
    {
        if (endpoint?.Scheme != "http" && endpoint?.Scheme != "ws")
        {
            throw new ArgumentException("WebSocket endpoint must use http or ws scheme", nameof(endpoint));
        }

        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _token = token;
    }

    public Uri Endpoint => _endpoint;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _listener = new HttpListener();
        _listener.Prefixes.Add(_endpoint.GetLeftPart(UriPartial.Authority) + "/");
        _listener.Start();

        await Task.CompletedTask.ConfigureAwait(false);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_listener != null)
        {
            _listener.Stop();
            _listener.Close();
            _listener = null;
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ITransport> AcceptAsync(CancellationToken cancellationToken = default)
    {
        if (_listener == null)
        {
            throw new InvalidOperationException("Server not started");
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            HttpListenerContext? context = null;

            try
            {
                context = await _listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            if (context == null)
            {
                continue;
            }

            // Verify authorization header
            var authHeader = context.Request.Headers["Authorization"];
            var expectedAuth = $"Bearer {_token.Value}";

            if (authHeader != expectedAuth)
            {
                context.Response.StatusCode = 401;
                context.Response.Close();
                continue;
            }

            // Check if it's a WebSocket request
            if (context.Request.IsWebSocketRequest)
            {
                HttpListenerWebSocketContext? wsContext = null;

                try
                {
                    wsContext = await context.AcceptWebSocketAsync(subProtocol: null).ConfigureAwait(false);
                }
                catch
                {
                    context.Response.StatusCode = 400;
                    context.Response.Close();
                    continue;
                }

                var transport = new WebSocketServerTransport(wsContext.WebSocket);
                yield return transport;
            }
            else
            {
                context.Response.StatusCode = 400;
                context.Response.Close();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
    }
}

/// <summary>
/// Internal sealed transport wrapping a server-side WebSocket connection.
/// </summary>
internal sealed class WebSocketServerTransport : ITransport
{
    private readonly WebSocket _webSocket;
    private TransportState _state = TransportState.Connected;
    private readonly object _stateLock = new();

    public WebSocketServerTransport(WebSocket webSocket)
    {
        _webSocket = webSocket ?? throw new ArgumentNullException(nameof(webSocket));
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
        var array = payload.ToArray();
        await _webSocket.SendAsync(new ArraySegment<byte>(array), WebSocketMessageType.Binary, endOfMessage: true, cancellationToken)
            .ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        var buffer = new byte[1024 * 64];

        try
        {
            while (true)
            {
                var result = await _webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), cancellationToken)
                    .ConfigureAwait(false);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    SetState(TransportState.Closed, null);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Binary && result.Count > 0)
                {
                    var payload = buffer.AsMemory(0, result.Count);
                    if (result.EndOfMessage)
                    {
                        yield return payload;
                    }
                }
            }
        }
        finally
        {
            if (_webSocket.State != WebSocketState.Closed)
            {
                try
                {
                    await _webSocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None)
                        .ConfigureAwait(false);
                }
                catch { }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_webSocket != null)
        {
            try
            {
                if (_webSocket?.State == WebSocketState.Open)
                {
                    await _webSocket!.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Disposed", CancellationToken.None)
                        .ConfigureAwait(false);
                }
            }
            catch { }
            finally
            {
                _webSocket?.Dispose();
            }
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

#pragma warning restore CS8425
