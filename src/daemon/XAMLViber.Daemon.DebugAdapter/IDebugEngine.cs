namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// Abstraction over a debugger engine (netcoredbg or vsdbg). Both engines speak DAP internally
/// but this interface provides a managed facade for the MCP debug tools.
/// </summary>
public interface IDebugEngine : IAsyncDisposable
{
    string Name { get; }
    DebugEngineCapabilities Capabilities { get; }
    bool IsRunning { get; }

    event EventHandler<DebugEventArgs>? StoppedEvent;
    event EventHandler<DebugEventArgs>? ContinuedEvent;
    event EventHandler<DebugEventArgs>? ExitedEvent;

    Task AttachAsync(int processId, CancellationToken ct);
    Task LaunchAsync(string executablePath, string[] args, CancellationToken ct);
    Task DetachAsync(CancellationToken ct);

    Task<BreakpointResult> SetBreakpointAsync(string file, int line, string? condition, CancellationToken ct);
    Task ContinueAsync(int? threadId, CancellationToken ct);
    Task StepAsync(int? threadId, StepKind kind, CancellationToken ct);
    Task<EvaluateResult> EvaluateAsync(string expression, int? frameId, CancellationToken ct);
    Task<IReadOnlyList<StackFrame>> GetStackAsync(int threadId, CancellationToken ct);
    Task<IReadOnlyList<Variable>> GetLocalsAsync(int frameId, CancellationToken ct);
}

public sealed record DebugEngineCapabilities(
    bool SupportsConditionalBreakpoints,
    bool SupportsFunctionBreakpoints,
    bool SupportsEditAndContinue,
    bool SupportsAsyncStacks,
    bool SupportsDataBreakpoints);

public enum StepKind { Over, Into, Out }

public sealed record BreakpointResult(string Id, bool Verified, string? Reason);

public sealed record EvaluateResult(string Value, string? Type);

public sealed record StackFrame(int Id, string Name, string? File, int? Line, int? Column);

public sealed record Variable(string Name, string Value, string? Type);

public sealed class DebugEventArgs : EventArgs
{
    public int? ThreadId { get; init; }
    public string? Reason { get; init; }
    public int? ExitCode { get; init; }
}
