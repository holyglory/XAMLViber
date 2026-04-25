namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// Engine-agnostic wrapper around an IDebugEngine. Provides a consistent session interface
/// for the MCP debug tools, regardless of which engine is active.
/// </summary>
public sealed class DebugSession : IAsyncDisposable
{
    public IDebugEngine Engine { get; }
    public string SessionId { get; }
    public BreakpointManager Breakpoints { get; }

    public event EventHandler<DebugEventArgs>? Stopped;
    public event EventHandler<DebugEventArgs>? Continued;
    public event EventHandler<DebugEventArgs>? Exited;

    public DebugSession(IDebugEngine engine)
    {
        Engine = engine ?? throw new ArgumentNullException(nameof(engine));
        SessionId = Guid.NewGuid().ToString("N")[..8];
        Breakpoints = new BreakpointManager(engine);

        // Wire up engine events
        engine.StoppedEvent += (s, e) => Stopped?.Invoke(this, e);
        engine.ContinuedEvent += (s, e) => Continued?.Invoke(this, e);
        engine.ExitedEvent += (s, e) => Exited?.Invoke(this, e);
    }

    public async ValueTask DisposeAsync()
    {
        await Engine.DisposeAsync().ConfigureAwait(false);
    }
}
