using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Abstractions;
using XAMLViber.Transport;

#pragma warning disable CA1510 // Use 'ArgumentNullException.ThrowIfNull' instead -- available only in net5.0+

namespace XAMLViber.Runtime;

/// <summary>
/// Entry point into the in-process debug server. Constructed once per app, started at launch.
/// </summary>
public sealed class XamlViberRuntime : IAsyncDisposable
{
    private readonly XamlViberOptions _options;
    private readonly IServiceProvider _services;
    private ToolRegistry? _toolRegistry;
    private McpServerHost? _server;
    private string? _tokenFilePath;
    private bool _running;

    public XamlViberRuntime(XamlViberOptions options, IServiceProvider services)
    {
#if !NETSTANDARD2_0
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(services);
#else
        if (options == null) throw new ArgumentNullException(nameof(options));
        if (services == null) throw new ArgumentNullException(nameof(services));
#endif
        _options = options;
        _services = services;
    }

    public XamlViberOptions Options => _options;

    public IMcpServer Server
    {
        get
        {
            if (_server == null)
            {
                throw new InvalidOperationException("Server not started yet.");
            }
            return _server;
        }
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_running)
        {
            throw new InvalidOperationException("Runtime is already running.");
        }

        // Validate options
        _options.Validate();

        // Resolve ToolRegistry from DI or create a new one
        _toolRegistry = _services.GetService<ToolRegistry>() ?? new ToolRegistry();

        // Register all tool providers
        var toolProviders = _services.GetServices<IToolProvider>();
        foreach (var provider in toolProviders)
        {
            provider.RegisterTools(_toolRegistry, _services);
        }

        // Generate auth token
        var authToken = AuthToken.Generate();

        // Determine the endpoint to bind to
        var bindEndpoint = _options.BindEndpoint ?? new Uri("ws://127.0.0.1:0/");

        // Create the transport server
        var transportServer = new WebSocketTransportServer(bindEndpoint, authToken);

        // Create and start the MCP server host
        _server = new McpServerHost(_toolRegistry, transportServer);
        await _server.StartAsync(cancellationToken).ConfigureAwait(false);

        // The actual endpoint after binding (may have random port resolved)
        var actualEndpoint = transportServer.Endpoint;

        // Write token file
        _tokenFilePath = _options.TokenFilePath ?? TokenFile.GetDefaultPath();
        TokenFile.Write(_tokenFilePath, actualEndpoint, authToken.Value);

        _running = true;
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_running)
        {
            return;
        }

        if (_server != null)
        {
            await _server.StopAsync(cancellationToken).ConfigureAwait(false);
        }

        // Delete token file if it exists
        if (_tokenFilePath != null && File.Exists(_tokenFilePath))
        {
            try
            {
                File.Delete(_tokenFilePath);
            }
            catch
            {
                // Suppress errors silently
            }
        }

        _server = null;
        _tokenFilePath = null;
        _running = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_running)
        {
            await StopAsync().ConfigureAwait(false);
        }

        if (_server != null)
        {
            await _server.DisposeAsync().ConfigureAwait(false);
        }
    }
}
