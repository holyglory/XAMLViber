using System.Text.Json;
using XAMLViber.Protocol;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime;
using XAMLViber.Transport;
using XAMLViber.Transport.Mcp;

namespace XAMLViber.Daemon;

public sealed class ClientConnection : IAsyncDisposable
{
    private readonly ITransport _transport;
    private readonly ToolRegistry _toolRegistry;
    private readonly SessionManager _sessionManager;
    private readonly string _clientId = Guid.NewGuid().ToString();
    private CancellationTokenSource? _disposeCts;

    public ClientConnection(ITransport transport, ToolRegistry toolRegistry, SessionManager sessionManager)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _toolRegistry = toolRegistry ?? throw new ArgumentNullException(nameof(toolRegistry));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
    }

    public string ClientId => _clientId;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _disposeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        try
        {
            await foreach (var payload in _transport.ReceiveAsync(_disposeCts.Token).ConfigureAwait(false))
            {
                try
                {
                    var message = McpMessageSerializer.Deserialize(payload);

                    if (message is McpRequest request)
                    {
                        var response = await HandleRequestAsync(request, _disposeCts.Token).ConfigureAwait(false);
                        var responseBytes = McpMessageSerializer.Serialize(response);
                        await _transport.SendAsync(responseBytes, _disposeCts.Token).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Error handling message: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            _disposeCts?.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposeCts?.Cancel();
        _disposeCts?.Dispose();
        await _transport.DisposeAsync().ConfigureAwait(false);
    }

    private async Task<McpResponse> HandleRequestAsync(McpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return request.Method switch
            {
                "tools/list" => HandleToolsList(request),
                "tools/call" => await HandleToolsCallAsync(request, cancellationToken),
                "sessions/list" => HandleSessionsList(request),
                "sessions/attach" => await HandleSessionsAttachAsync(request, cancellationToken),
                "sessions/stop" => await HandleSessionsStopAsync(request, cancellationToken),
                _ => new McpResponse
                {
                    Id = request.Id,
                    Error = new McpError(-32601, "Method not found")
                }
            };
        }
        catch (Exception ex)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, $"Internal error: {ex.Message}")
            };
        }
    }

    private McpResponse HandleToolsList(McpRequest request)
    {
        var tools = _toolRegistry.List();
        var toolDefs = tools.Select(t => new
        {
            t.Name,
            t.Description,
            t.InputSchema
        }).ToList();

        var result = new { tools = toolDefs };

        return new McpResponse
        {
            Id = request.Id,
            Result = result
        };
    }

    private async Task<McpResponse> HandleToolsCallAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (request.Params is not JsonElement paramsElement)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Invalid params")
            };
        }

        var name = paramsElement.TryGetProperty("name", out var nameProp)
            ? nameProp.GetString()
            : null;

        var arguments = paramsElement.TryGetProperty("arguments", out var argsProp)
            ? argsProp
            : (JsonElement?)null;

        if (string.IsNullOrEmpty(name))
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Missing tool name")
            };
        }

        var call = new ToolCall(name, arguments);
        var result = await _toolRegistry.DispatchAsync(call, cancellationToken).ConfigureAwait(false);

        return new McpResponse
        {
            Id = request.Id,
            Result = result
        };
    }

    private McpResponse HandleSessionsList(McpRequest request)
    {
        var sessions = _sessionManager.Active
            .Cast<Session>()
            .Select(s => s.Info)
            .ToList();

        return new McpResponse
        {
            Id = request.Id,
            Result = new { sessions }
        };
    }

    private async Task<McpResponse> HandleSessionsAttachAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (request.Params is not JsonElement paramsElement)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Invalid params")
            };
        }

        var endpoint = paramsElement.TryGetProperty("endpoint", out var endpointProp)
            ? endpointProp.GetString()
            : null;

        var token = paramsElement.TryGetProperty("token", out var tokenProp)
            ? tokenProp.GetString()
            : null;

        if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(token))
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Missing endpoint or token")
            };
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Invalid endpoint URI")
            };
        }

        try
        {
            var session = await _sessionManager.AttachAsync(uri, token, cancellationToken).ConfigureAwait(false);
            return new McpResponse
            {
                Id = request.Id,
                Result = new { session = ((Session)session).Info }
            };
        }
        catch (Exception ex)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, $"Attach failed: {ex.Message}")
            };
        }
    }

    private async Task<McpResponse> HandleSessionsStopAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (request.Params is not JsonElement paramsElement)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Invalid params")
            };
        }

        var sessionId = paramsElement.TryGetProperty("sessionId", out var sessionIdProp)
            ? sessionIdProp.GetString()
            : null;

        if (string.IsNullOrEmpty(sessionId))
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Missing sessionId")
            };
        }

        try
        {
            await _sessionManager.StopAsync(sessionId, cancellationToken).ConfigureAwait(false);
            return new McpResponse
            {
                Id = request.Id,
                Result = new { stopped = true }
            };
        }
        catch (Exception ex)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, $"Stop failed: {ex.Message}")
            };
        }
    }
}
