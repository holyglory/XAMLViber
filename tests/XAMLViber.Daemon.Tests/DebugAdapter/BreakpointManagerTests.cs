using Xunit;
using XAMLViber.Daemon.DebugAdapter;

namespace XAMLViber.Daemon.Tests.DebugAdapter;

public sealed class BreakpointManagerTests
{
    [Fact]
    public async Task SetAsync_WithValidInputs_ReturnsBreakpoint()
    {
        // Arrange
        var mockEngine = new MockDebugEngine();
        var manager = new BreakpointManager(mockEngine);

        // Act
        var result = await manager.SetAsync("/path/to/file.cs", 42, null);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("1", result.Id);
        Assert.True(result.IsVerified);
        Assert.Equal("/path/to/file.cs", result.File);
        Assert.Equal(42, result.Line);
    }

    [Fact]
    public async Task SetAsync_WithCondition_PassesConditionToEngine()
    {
        // Arrange
        var mockEngine = new MockDebugEngine();
        var manager = new BreakpointManager(mockEngine);

        // Act
        var result = await manager.SetAsync("/path/to/file.cs", 42, "x == 5");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("x == 5", result.Condition);
    }

    [Fact]
    public async Task List_WithMultipleBreakpoints_ReturnsAll()
    {
        // Arrange
        var mockEngine = new MockDebugEngineWithUniqueIds();
        var manager = new BreakpointManager(mockEngine);
        await manager.SetAsync("/file1.cs", 10, null);
        await manager.SetAsync("/file2.cs", 20, null);

        // Act
        var result = manager.List();

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task RemoveAsync_WithValidId_RemovesBreakpoint()
    {
        // Arrange
        var mockEngine = new MockDebugEngineWithUniqueIds();
        var manager = new BreakpointManager(mockEngine);
        var bp = await manager.SetAsync("/file.cs", 10, null);

        // Act
        await manager.RemoveAsync(bp.Id);
        var result = manager.List();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task SetAsync_WithInvalidLine_Throws()
    {
        // Arrange
        var mockEngine = new MockDebugEngineWithUniqueIds();
        var manager = new BreakpointManager(mockEngine);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => manager.SetAsync("/file.cs", 0, null));
    }

    [Fact]
    public async Task SetAsync_WithEmptyFile_Throws()
    {
        // Arrange
        var mockEngine = new MockDebugEngineWithUniqueIds();
        var manager = new BreakpointManager(mockEngine);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => manager.SetAsync("", 10, null));
    }
}

internal sealed class MockDebugEngineWithUniqueIds : IDebugEngine
{
    private int _nextBpId = 1;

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
    {
        var id = (_nextBpId++).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Task.FromResult(new BreakpointResult(id, true, null));
    }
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
