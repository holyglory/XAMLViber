using System.Text.Json;
using XAMLViber.Abstractions;
using XAMLViber.Protocol;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime;
using XAMLViber.Transport;
using XAMLViber.Transport.Mcp;

namespace XAMLViber.Mcp.Facade;

public sealed class McpFacadeServer : IMcpServer
{
    private readonly FacadeOptions _options;
    private readonly ToolForwarder _forwarder;
    private readonly SessionRouter _router;
    private WebSocketTransportServer? _transportServer;
    private CancellationTokenSource? _stopCts;
    private Task? _acceptLoopTask;

    public McpFacadeServer(FacadeOptions options, ToolForwarder forwarder, SessionRouter router)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _forwarder = forwarder ?? throw new ArgumentNullException(nameof(forwarder));
        _router = router ?? throw new ArgumentNullException(nameof(router));
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _stopCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Generate auth token for the facade
        var token = GenerateAuthToken();
        var authToken = new AuthToken(token);

        // Bind transport server
        var endpoint = _options.BindEndpoint ?? new Uri("ws://127.0.0.1:0");
        _transportServer = new WebSocketTransportServer(endpoint, authToken);
        await _transportServer.StartAsync(cancellationToken).ConfigureAwait(false);

        // Write token file if configured
        if (!string.IsNullOrEmpty(_options.TokenFilePath))
        {
            TokenFile.Write(_options.TokenFilePath, _transportServer.Endpoint, token);
        }

        // Start accept loop
        _acceptLoopTask = RunAcceptLoopAsync(_transportServer, _stopCts.Token);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _stopCts?.Cancel();

        if (_acceptLoopTask != null)
        {
            try
            {
                await _acceptLoopTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
        }

        if (_transportServer != null)
        {
            await _transportServer.StopAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public IReadOnlyList<ToolDefinition> GetTools()
    {
        return _forwarder.GetTools();
    }

    public Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        return _forwarder.ForwardAsync(call, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _stopCts?.Cancel();
        _stopCts?.Dispose();

        if (_transportServer != null)
        {
            await _transportServer.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task RunAcceptLoopAsync(WebSocketTransportServer transportServer, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var transport in transportServer.AcceptAsync(cancellationToken).ConfigureAwait(false))
            {
                // Spawn a task to handle this connection
                _ = HandleClientAsync(transport, cancellationToken);
            }
        }
        catch (OperationCanceledException) { }
        catch { }
    }

    private async Task HandleClientAsync(ITransport transport, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var payload in transport.ReceiveAsync(cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    var message = McpMessageSerializer.Deserialize(payload);

                    if (message is McpRequest request)
                    {
                        var response = await HandleRequestAsync(request, cancellationToken).ConfigureAwait(false);
                        var responseBytes = McpMessageSerializer.Serialize(response);
                        await transport.SendAsync(responseBytes, cancellationToken).ConfigureAwait(false);
                    }
                }
                catch { }
            }
        }
        catch (OperationCanceledException) { }
        catch { }
        finally
        {
            await transport.DisposeAsync().ConfigureAwait(false);
        }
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
        catch (Exception)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, "Internal error")
            };
        }
    }

    private McpResponse HandleToolsList(McpRequest request)
    {
        var tools = GetTools();
        var toolDefs = tools.Select(t => new
        {
            t.Name,
            t.Description,
            t.InputSchema
        }).ToList();

        return new McpResponse
        {
            Id = request.Id,
            Result = new { tools = toolDefs }
        };
    }

    private async Task<McpResponse> HandleToolsCallAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (request.Params is not JsonElement paramsElement)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Invalid request parameters")
            };
        }

        var toolName = paramsElement.GetProperty("name").GetString() ?? "";
        var toolArgs = paramsElement.GetProperty("arguments");

        var call = new ToolCall(toolName, toolArgs);

        try
        {
            var result = await _forwarder.ForwardAsync(call, cancellationToken).ConfigureAwait(false);

            var resultJson = new
            {
                success = !result.IsError,
                content = result.Content
            };

            return new McpResponse
            {
                Id = request.Id,
                Result = resultJson
            };
        }
        catch (Exception)
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, "Tool call failed")
            };
        }
    }

    private McpResponse HandleSessionsList(McpRequest request)
    {
        var sessions = _router.AllSessions.Select(s => new
        {
            s.Info.SessionId,
            s.Info.ProjectName,
            s.Info.Device.DisplayName,
            State = s.Info.State.ToString()
        }).ToList();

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
                Error = new McpError(-32602, "Invalid request parameters")
            };
        }

        var endpointStr = paramsElement.GetProperty("endpoint").GetString();
        var authToken = paramsElement.GetProperty("authToken").GetString();

        if (string.IsNullOrEmpty(endpointStr) || string.IsNullOrEmpty(authToken))
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32602, "Missing endpoint or authToken")
            };
        }

        try
        {
            var endpoint = new Uri(endpointStr);
            var session = await _router._sessionManager.AttachAsync(endpoint, authToken, cancellationToken).ConfigureAwait(false);

            return new McpResponse
            {
                Id = request.Id,
                Result = new
                {
                    sessionId = session.Info.SessionId,
                    status = "attached"
                }
            };
        }
        catch
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, "Failed to attach")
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
                Error = new McpError(-32602, "Invalid request parameters")
            };
        }

        var sessionId = paramsElement.GetProperty("sessionId").GetString();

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
            await _router._sessionManager.StopAsync(sessionId, cancellationToken).ConfigureAwait(false);

            return new McpResponse
            {
                Id = request.Id,
                Result = new { status = "stopped" }
            };
        }
        catch
        {
            return new McpResponse
            {
                Id = request.Id,
                Error = new McpError(-32603, "Failed to stop")
            };
        }
    }

    private static string GenerateAuthToken()
    {
        return Guid.NewGuid().ToString("N");
    }
}
