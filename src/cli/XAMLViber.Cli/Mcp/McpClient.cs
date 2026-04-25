using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using XAMLViber.Abstractions;
using XAMLViber.Protocol;
using XAMLViber.Protocol.Tools;
using XAMLViber.Transport;

namespace XAMLViber.Cli.Mcp;

/// <summary>
/// MCP client that connects directly to a running app's in-process MCP server.
/// Uses WebSocketTransport for communication.
/// </summary>
public sealed class McpClient : IMcpClient
{
    private readonly Uri _endpoint;
    private readonly string _token;
    private WebSocketTransport? _transport;
    private CancellationTokenSource? _receiveTaskCts;
    private Task? _receiveTask;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<McpResponse>> _pendingRequests = new();
    private static int _requestIdCounter;

    public McpClient(Uri endpoint, string token)
    {
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _token = token ?? throw new ArgumentNullException(nameof(token));
    }

    public async Task ConnectAsync(Uri endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var authToken = new AuthToken(_token);
            _transport = new WebSocketTransport(endpoint, authToken);
            _receiveTaskCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _receiveTask = ReceiveLoopAsync(_receiveTaskCts.Token);
            await Task.CompletedTask.ConfigureAwait(false);
        }
        catch
        {
            await DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task<IReadOnlyList<ToolDefinition>> ListToolsAsync(CancellationToken cancellationToken = default)
    {
        var request = new McpRequest
        {
            Id = GetNextRequestId(),
            Method = "tools/list",
            Params = null,
        };

        var response = await SendRequestAsync(request, cancellationToken).ConfigureAwait(false);

        if (response.Error != null)
        {
            throw new InvalidOperationException($"MCP error: {response.Error.Message}");
        }

        if (response.Result is not JsonElement jsonElement)
        {
            return new List<ToolDefinition>();
        }

        try
        {
            var toolsArray = jsonElement.GetProperty("tools").EnumerateArray().ToList();
            var tools = new List<ToolDefinition>();

            foreach (var tool in toolsArray)
            {
                var name = tool.GetProperty("name").GetString() ?? "";
                var description = tool.GetProperty("description").GetString() ?? "";

                var inputSchema = ParseSchema(tool.GetProperty("inputSchema"));

                tools.Add(new ToolDefinition(name, description, inputSchema));
            }

            return tools;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to parse tools/list response", ex);
        }
    }

    public async Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        var request = new McpRequest
        {
            Id = GetNextRequestId(),
            Method = "tools/call",
            Params = new { call.Name, arguments = call.Arguments },
        };

        var response = await SendRequestAsync(request, cancellationToken).ConfigureAwait(false);

        if (response.Error != null)
        {
            return new ToolResult(
                IsError: true,
                Content: new[] { new TextToolContent($"MCP error: {response.Error.Message}") }
            );
        }

        if (response.Result is not JsonElement resultElement)
        {
            return new ToolResult(
                IsError: true,
                Content: new[] { new TextToolContent("Invalid response format") }
            );
        }

        try
        {
            var isError = resultElement.TryGetProperty("isError", out var errorProp)
                ? errorProp.GetBoolean()
                : false;

            var contents = new List<ToolContent>();

            if (resultElement.TryGetProperty("content", out var contentProp))
            {
                foreach (var item in contentProp.EnumerateArray())
                {
                    var type = item.GetProperty("type").GetString() ?? "";
                    var content = ParseToolContent(type, item);
                    if (content != null)
                    {
                        contents.Add(content);
                    }
                }
            }

            return new ToolResult(isError, contents);
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new[] { new TextToolContent($"Failed to parse tool result: {ex.Message}") }
            );
        }
    }

    public async IAsyncEnumerable<object> SubscribeAsync(string eventName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // M1 minimal implementation: return empty async enumerable
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }

    public async ValueTask DisposeAsync()
    {
        _receiveTaskCts?.Cancel();
        _receiveTaskCts?.Dispose();

        if (_receiveTask != null)
        {
            try
            {
                await _receiveTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
        }

        if (_transport != null)
        {
            await _transport.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task<McpResponse> SendRequestAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (_transport == null)
        {
            throw new InvalidOperationException("Client not connected.");
        }

        var tcs = new TaskCompletionSource<McpResponse>();
        _pendingRequests.TryAdd(request.Id, tcs);

        try
        {
            var bytes = McpMessageSerializer.Serialize(request);
            await _transport.SendAsync(bytes, cancellationToken).ConfigureAwait(false);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(30));

            return await tcs.Task.ConfigureAwait(false);
        }
        finally
        {
            _pendingRequests.TryRemove(request.Id, out _);
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_transport == null)
            {
                return;
            }

            await foreach (var payload in _transport.ReceiveAsync(cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    var message = McpMessageSerializer.Deserialize(payload);

                    if (message is McpResponse response)
                    {
                        if (_pendingRequests.TryRemove(response.Id, out var tcs))
                        {
                            tcs.SetResult(response);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log or handle deserialization errors
                    Console.Error.WriteLine($"Error deserializing MCP message: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Receive loop error: {ex.Message}");
        }
    }

    private static string GetNextRequestId()
    {
        return Interlocked.Increment(ref _requestIdCounter).ToString(CultureInfo.InvariantCulture);
    }

    private static ToolSchema ParseSchema(JsonElement element)
    {
        var type = element.GetProperty("type").GetString() ?? "object";

        IReadOnlyDictionary<string, ToolSchema>? properties = null;
        if (element.TryGetProperty("properties", out var propsProp))
        {
            var dict = new Dictionary<string, ToolSchema>();
            foreach (var prop in propsProp.EnumerateObject())
            {
                dict[prop.Name] = ParseSchema(prop.Value);
            }
            properties = dict;
        }

        IReadOnlyList<string>? required = null;
        if (element.TryGetProperty("required", out var reqProp))
        {
            required = reqProp.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
        }

        var description = element.TryGetProperty("description", out var descProp)
            ? descProp.GetString()
            : null;

        ToolSchema? items = null;
        if (element.TryGetProperty("items", out var itemsProp))
        {
            items = ParseSchema(itemsProp);
        }

        return new ToolSchema(type, properties, required, description, items);
    }

    private static ToolContent? ParseToolContent(string type, JsonElement element)
    {
        return type switch
        {
            "text" => new TextToolContent(element.GetProperty("text").GetString() ?? ""),
            "image" => new ImageToolContent(
                element.GetProperty("mimeType").GetString() ?? "image/png",
                element.GetProperty("base64Data").GetString() ?? ""
            ),
            "json" => new JsonToolContent(element.GetProperty("value")),
            _ => null,
        };
    }
}
