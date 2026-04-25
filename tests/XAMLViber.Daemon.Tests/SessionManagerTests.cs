using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Daemon.Tests;

public sealed class SessionManagerTests
{
    [Fact]
    public async Task Attach_Registers_Session()
    {
        // Arrange
        var manager = new SessionManager();
        var fakeClient = new FakeMcpClient();
        var endpoint = new Uri("ws://localhost:9000");

        // Act
        var session = await manager.AttachAsync(endpoint, "test-token");

        // Assert
        Assert.NotNull(session);
        Assert.Single(manager.Active);
        Assert.NotNull(session.Info);
        Assert.Equal(SessionState.Running, session.Info.State);
        // Verify device was detected
        Assert.NotNull(session.Info.Device);
    }

    [Fact]
    public async Task Stop_Removes_Session()
    {
        // Arrange
        var manager = new SessionManager();
        var endpoint = new Uri("ws://localhost:9000");
        var sessionObj = await manager.AttachAsync(endpoint, "test-token");
        Assert.NotNull(sessionObj);
        var sessionId = sessionObj.Info.SessionId;

        // Act
        await manager.StopAsync(sessionId);

        // Assert
        Assert.Empty(manager.Active);
        Assert.Null(manager.Find(sessionId));
    }
}

/// <summary>
/// Minimal fake MCP client for testing.
/// </summary>
internal sealed class FakeMcpClient : IMcpClient
{
    public Task ConnectAsync(Uri endpoint, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<ToolDefinition>> ListToolsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ToolDefinition>>(new List<ToolDefinition>());

    public Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default)
        => Task.FromResult(new ToolResult(false, new[] { new TextToolContent("OK") }));

    public async IAsyncEnumerable<object> SubscribeAsync(string eventName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;
}
