namespace XAMLViber.Daemon.DebugAdapter;

public sealed class BreakpointManager
{
    private readonly IDebugEngine _engine;
    private readonly Dictionary<string, Breakpoint> _breakpoints = new();

    public BreakpointManager(IDebugEngine engine)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
    }

    public async Task<Breakpoint> SetAsync(string file, int line, string? condition = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(file))
            throw new ArgumentException("File cannot be empty.", nameof(file));
        if (line <= 0)
            throw new ArgumentException("Line must be positive.", nameof(line));

        var result = await _engine.SetBreakpointAsync(file, line, condition, cancellationToken).ConfigureAwait(false);
        var breakpoint = new Breakpoint(result.Id, file, line, condition, result.Verified);

        _breakpoints[result.Id] = breakpoint;
        return breakpoint;
    }

    public Task RemoveAsync(string breakpointId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(breakpointId))
            throw new ArgumentException("Breakpoint ID cannot be empty.", nameof(breakpointId));

        _breakpoints.Remove(breakpointId);
        // In a full implementation, we'd send a setBreakpoints DAP call to remove it from the engine.
        // For now, we just remove it from our tracking.
        return Task.CompletedTask;
    }

    public IReadOnlyList<Breakpoint> List() => _breakpoints.Values.ToList();
}

public sealed record Breakpoint(string Id, string File, int Line, string? Condition, bool IsVerified);
