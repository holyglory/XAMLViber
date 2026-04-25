using Xunit;
using XAMLViber.Daemon.DebugAdapter;

namespace XAMLViber.Daemon.Tests.DebugAdapter;

public sealed class DebugEngineRegistryTests
{
    [Fact]
    public void Register_AddsFactor_ToRegistry()
    {
        // Arrange
        var registry = new DebugEngineRegistry();
        var mockEngine = new MockDebugEngine();

        // Act
        registry.Register("test_engine", options => mockEngine);

        // Assert
        Assert.Contains("test_engine", registry.AvailableEngines);
    }

    [Fact]
    public void Create_UnknownEngine_ThrowsKeyNotFoundException()
    {
        // Arrange
        var registry = new DebugEngineRegistry();
        var options = new TestDebugEngineOptions();

        // Act & Assert
        Assert.Throws<KeyNotFoundException>(() => registry.Create("unknown", options));
    }

    [Fact]
    public void Create_WithValidOptions_ReturnsEngine()
    {
        // Arrange
        var registry = new DebugEngineRegistry();
        var mockEngine = new MockDebugEngine();
        registry.Register("test_engine", options => mockEngine);
        var options2 = new TestDebugEngineOptions();

        // Act
        var result = registry.Create("test_engine", options2);

        // Assert
        Assert.Same(mockEngine, result);
    }

    [Fact]
    public void AvailableEngines_ReturnsRegisteredEngines()
    {
        // Arrange
        var registry = new DebugEngineRegistry();
        registry.Register("engine1", options => new MockDebugEngine());
        registry.Register("engine2", options => new MockDebugEngine());

        // Act
        var engines = registry.AvailableEngines;

        // Assert
        Assert.Equal(2, engines.Count);
        Assert.Contains("engine1", engines);
        Assert.Contains("engine2", engines);
    }
}

internal sealed class MockDebugEngine : IDebugEngine
{
    public string Name => "mock";
    public DebugEngineCapabilities Capabilities => new(false, false, false, false, false);
    public bool IsRunning => false;

    public event EventHandler<DebugEventArgs>? StoppedEvent;
    public event EventHandler<DebugEventArgs>? ContinuedEvent;
    public event EventHandler<DebugEventArgs>? ExitedEvent;

    public Task AttachAsync(int processId, CancellationToken ct) => Task.CompletedTask;
    public Task LaunchAsync(string executablePath, string[] args, CancellationToken ct) => Task.CompletedTask;
    public Task DetachAsync(CancellationToken ct) => Task.CompletedTask;
    public Task<BreakpointResult> SetBreakpointAsync(string file, int line, string? condition, CancellationToken ct)
        => Task.FromResult(new BreakpointResult("1", true, null));
    public Task ContinueAsync(int? threadId, CancellationToken ct) => Task.CompletedTask;
    public Task StepAsync(int? threadId, StepKind kind, CancellationToken ct) => Task.CompletedTask;
    public Task<EvaluateResult> EvaluateAsync(string expression, int? frameId, CancellationToken ct)
        => Task.FromResult(new EvaluateResult("0", "int"));
    public Task<IReadOnlyList<StackFrame>> GetStackAsync(int threadId, CancellationToken ct)
        => Task.FromResult((IReadOnlyList<StackFrame>)new List<StackFrame>());
    public Task<IReadOnlyList<Variable>> GetLocalsAsync(int frameId, CancellationToken ct)
        => Task.FromResult((IReadOnlyList<Variable>)new List<Variable>());
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed record TestDebugEngineOptions : IDebugEngineOptions;
