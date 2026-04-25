using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Daemon.Internal.RemoteAdapters;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Daemon.Tests.Session;

public sealed class RemoteInputSimulatorTests
{
    [Fact]
    public async Task ClickAsync_Calls_Click_Tool()
    {
        // Arrange
        var fakeClient = new CapturingMcpClient();
        var simulator = new RemoteInputSimulator(fakeClient);

        // Act
        await simulator.ClickAsync("element-123");

        // Assert
        Assert.Single(fakeClient.CapturedCalls);
        Assert.Equal("click", fakeClient.CapturedCalls[0].Name);
    }

    [Fact]
    public async Task ClickAsync_Propagates_Error()
    {
        // Arrange
        var fakeClient = new ErrorMcpClient("Click failed");
        var simulator = new RemoteInputSimulator(fakeClient);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => simulator.ClickAsync("element-123")
        );
    }
}

/// <summary>
/// Capturing fake MCP client for testing.
/// </summary>
internal sealed class CapturingMcpClient : IMcpClient
{
    public List<ToolCall> CapturedCalls { get; } = new();

    public Task ConnectAsync(Uri endpoint, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<ToolDefinition>> ListToolsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ToolDefinition>>(new List<ToolDefinition>());

    public Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        CapturedCalls.Add(call);
        return Task.FromResult(new ToolResult(false, new[] { new TextToolContent("OK") }));
    }

    public async IAsyncEnumerable<object> SubscribeAsync(string eventName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;
}

/// <summary>
/// Error-returning fake MCP client for testing error handling.
/// </summary>
internal sealed class ErrorMcpClient : IMcpClient
{
    private readonly string _errorMessage;

    public ErrorMcpClient(string errorMessage)
    {
        _errorMessage = errorMessage;
    }

    public Task ConnectAsync(Uri endpoint, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<ToolDefinition>> ListToolsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ToolDefinition>>(new List<ToolDefinition>());

    public Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        var result = new ToolResult(true, new[] { new TextToolContent(_errorMessage) });
        return Task.FromResult(result);
    }

    public async IAsyncEnumerable<object> SubscribeAsync(string eventName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;
}
