using XAMLViber.Abstractions;
using XAMLViber.Daemon.Internal.RemoteAdapters;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Daemon;

/// <summary>
/// Daemon-side view of a running debuggee. Proxies calls over the transport to the in-app runtime.
/// </summary>
public sealed class Session : ISession
{
    private readonly SessionInfo _info;
    private readonly IMcpClient _client;
    private readonly IVisualTreeInspector _visualTree;
    private readonly IInputSimulator _input;
    private readonly IXamlSource _xaml;
    private readonly IScreenshotProvider _screenshots;
    private readonly IDiagnosticsCollector _diagnostics;
    private readonly IHotReloadClient _hotReload;

    public Session(SessionInfo info, IMcpClient client)
    {
        _info = info ?? throw new ArgumentNullException(nameof(info));
        _client = client ?? throw new ArgumentNullException(nameof(client));

        // Wire up remote adapters
        _visualTree = new RemoteVisualTreeInspector(client);
        _input = new RemoteInputSimulator(client);
        _xaml = new RemoteXamlSource(client);
        _screenshots = new RemoteScreenshotProvider(client);
        _diagnostics = new RemoteDiagnosticsCollector(client);
        _hotReload = new RemoteHotReloadClient(client);
    }

    public SessionInfo Info => _info;

    public IVisualTreeInspector VisualTree => _visualTree;

    public IInputSimulator Input => _input;

    public IXamlSource Xaml => _xaml;

    public IScreenshotProvider Screenshots => _screenshots;

    public IDiagnosticsCollector Diagnostics => _diagnostics;

    public IHotReloadClient HotReload => _hotReload;

    /// <summary>
    /// Exposes the underlying MCP client for the facade to forward tool calls.
    /// </summary>
    public IMcpClient Client => _client;

    public event EventHandler<SessionStateChangedEventArgs>? StateChanged;

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync().ConfigureAwait(false);
    }
}
