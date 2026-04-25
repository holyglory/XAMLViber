using XAMLViber.Protocol;
using XAMLViber.Protocol.Tools;
using XAMLViber.Transport;

namespace XAMLViber.Runtime.Internal;

/// <summary>
/// Handles a single per-connection request/response loop.
/// </summary>
internal sealed class ConnectionHandler
{
    private readonly ToolRegistry _toolRegistry;
    private readonly ITransport _transport;

    public ConnectionHandler(ToolRegistry toolRegistry, ITransport transport)
    {
        _toolRegistry = toolRegistry ?? throw new ArgumentNullException(nameof(toolRegistry));
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    /// <summary>
    /// Runs the per-connection loop: reads messages, dispatches, writes responses.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var rawBytes in _transport.ReceiveAsync(cancellationToken))
            {
                try
                {
                    var message = McpMessageSerializer.Deserialize(rawBytes);

                    if (message is not McpRequest request)
                    {
                        // Ignore notifications and responses for now
                        continue;
                    }

                    var response = await HandleRequestAsync(request, cancellationToken);
                    var responseBytes = McpMessageSerializer.Serialize(response);
                    await _transport.SendAsync(responseBytes, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // Log per-message exception, don't crash the loop
                    // TODO: Add logging when ILogger is available
                    System.Diagnostics.Debug.WriteLine($"Error processing message: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when connection closes
        }
        catch (Exception ex)
        {
            // Connection error
            System.Diagnostics.Debug.WriteLine($"Connection error: {ex.Message}");
        }
        finally
        {
            await _transport.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task<McpResponse> HandleRequestAsync(McpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return request.Method switch
            {
                "tools/list" => await HandleToolsListAsync(request, cancellationToken),
                "tools/call" => await HandleToolsCallAsync(request, cancellationToken),
                _ => new McpResponse
                {
                    Id = request.Id,
                    Error = new McpError(-32601, "Method not found"),
                },
            };
        }
        catch (Exception ex)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, $"Internal error: {ex.Message}"),
            };
        }
    }

    private Task<McpResponse> HandleToolsListAsync(McpRequest request, CancellationToken cancellationToken)
    {
        var tools = _toolRegistry.List();
        var response = new McpResponse
        {
            Id = request.Id,
            Result = new { tools },
        };
        return Task.FromResult(response);
    }

    private async Task<McpResponse> HandleToolsCallAsync(McpRequest request, CancellationToken cancellationToken)
    {
        // Parse Params as ToolCall
        if (request.Params == null)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Missing params"),
            };
        }

        // Convert params to ToolCall
        ToolCall toolCall;
        try
        {
            if (request.Params is not System.Text.Json.JsonElement jsonElem)
            {
                // If it's a JsonElement, we can use it; otherwise, serialize and deserialize
                var json = System.Text.Json.JsonSerializer.Serialize(request.Params);
                var doc = System.Text.Json.JsonDocument.Parse(json);
                jsonElem = doc.RootElement;
            }

            var name = jsonElem.TryGetProperty("name", out var nameProp)
                ? nameProp.GetString()
                : null;
            var argsText = jsonElem.TryGetProperty("arguments", out var argsProp)
                ? argsProp.GetRawText()
                : null;

            if (string.IsNullOrEmpty(name))
            {
                return new McpResponse
                {
                    Id = request.Id,
                    Error = new McpError(-32602, "Missing tool name"),
                };
            }

            var parsedArgs = !string.IsNullOrEmpty(argsText)
                ? System.Text.Json.JsonSerializer.Deserialize<object>(argsText!)
                : null;

            toolCall = new ToolCall(name!, parsedArgs);
        }
        catch (Exception ex)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, $"Invalid params: {ex.Message}"),
            };
        }

        // Dispatch the tool call
        var result = await _toolRegistry.DispatchAsync(toolCall, cancellationToken).ConfigureAwait(false);

        var response = new McpResponse
        {
            Id = request.Id,
            Result = new
            {
                content = result.Content,
                isError = result.IsError,
            },
        };

        return response;
    }
}
