using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// Thin DAP (Debug Adapter Protocol) client over stdin/stdout streams.
/// Handles message framing (Content-Length headers), seq number correlation,
/// and event/response demuxing.
/// </summary>
public sealed class DapClient : IAsyncDisposable
{
    private readonly Stream _input;
    private readonly Stream _output;
    private int _nextSeq = 1;
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _pendingResponses = new();
    private readonly Channel<DapEvent> _eventChannel = Channel.CreateUnbounded<DapEvent>();
    private CancellationTokenSource? _cts;
    private Task? _readLoopTask;

    public DapClient(Stream input, Stream output)
    {
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _cts = new CancellationTokenSource();
        _readLoopTask = ReadLoopAsync(_cts.Token);
    }

    public async Task<TResponse> SendAsync<TResponse>(string command, object? arguments, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("Command cannot be empty.", nameof(command));

        var seq = Interlocked.Increment(ref _nextSeq);
        var tcs = new TaskCompletionSource<JsonElement>();
        _pendingResponses[seq] = tcs;

        try
        {
            var request = new
            {
                type = "request",
                seq,
                command,
                arguments
            };

            var json = JsonSerializer.Serialize(request);
            var frameData = Encoding.UTF8.GetBytes(json);
            var header = $"Content-Length: {frameData.Length}\r\n\r\n";

            await _output.WriteAsync(Encoding.UTF8.GetBytes(header), cancellationToken).ConfigureAwait(false);
            await _output.WriteAsync(frameData, cancellationToken).ConfigureAwait(false);
            await _output.FlushAsync(cancellationToken).ConfigureAwait(false);

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linkedCts.CancelAfter(TimeSpan.FromSeconds(30));

            var response = await tcs.Task.ConfigureAwait(false);
            return JsonSerializer.Deserialize<TResponse>(response.GetRawText())
                   ?? throw new InvalidOperationException("Failed to deserialize response.");
        }
        finally
        {
            _pendingResponses.TryRemove(seq, out _);
        }
    }

    public IAsyncEnumerable<DapEvent> EventsAsync(CancellationToken cancellationToken)
    {
        return _eventChannel.Reader.ReadAllAsync(cancellationToken);
    }

    private async Task ReadLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var reader = new StreamReader(_input, Encoding.UTF8, leaveOpen: true);
            while (!cancellationToken.IsCancellationRequested)
            {
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string? line;
                while ((line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false)) != null && line.Length > 0)
                {
                    var parts = line.Split(':', 2);
                    if (parts.Length == 2)
                        headers[parts[0].Trim()] = parts[1].Trim();
                }

                if (!headers.TryGetValue("Content-Length", out var contentLengthStr) ||
                    !int.TryParse(contentLengthStr, out var contentLength))
                {
                    break;
                }

                var buffer = new char[contentLength];
                var readCount = await reader.ReadAsync(buffer, 0, contentLength).ConfigureAwait(false);
                if (readCount != contentLength)
                    break;

                var json = new string(buffer);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var type = root.GetProperty("type").GetString();
                if (type == "response")
                {
                    var seq = root.GetProperty("seq").GetInt32();
                    if (_pendingResponses.TryRemove(seq, out var tcs))
                    {
                        if (root.TryGetProperty("body", out var body))
                            tcs.SetResult(body);
                        else
                            tcs.SetResult(JsonDocument.Parse("{}").RootElement);
                    }
                }
                else if (type == "event")
                {
                    var eventType = root.GetProperty("event").GetString() ?? "unknown";
                    var body = root.TryGetProperty("body", out var b) ? b : JsonDocument.Parse("{}").RootElement;
                    await _eventChannel.Writer.WriteAsync(new DapEvent(eventType, body), cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown
        }
        catch (Exception)
        {
            // Log but don't crash
        }
        finally
        {
            _eventChannel.Writer.TryComplete();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();

        if (_readLoopTask != null)
        {
            try
            {
                await _readLoopTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _eventChannel.Writer.TryComplete();
        _input.Dispose();
        _output.Dispose();
    }
}

public sealed record DapEvent(string Type, JsonElement Body);
