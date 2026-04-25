using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Facade;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime;

namespace XAMLViber.Mcp.Tools.Tests.Facade;

public sealed class ToolForwarderTests
{
    [Fact]
    public async Task ForwardAsync_LocalTool_DispatchesToLocalRegistry()
    {
        // Arrange
        var toolRegistry = new ToolRegistry();
        var emptySchema = new ToolSchema("object");
        var toolDef = new ToolDefinition("local_tool", "A local tool", emptySchema);
        toolRegistry.Register(toolDef, async (call, ct) =>
        {
            return new ToolResult(
                IsError: false,
                Content: new[] { new TextToolContent("local result") });
        });

        var sessionManager = new SessionManager();
        var router = new SessionRouter(sessionManager);
        var forwarder = new ToolForwarder(toolRegistry, router);

        var call = new ToolCall("local_tool", null);

        // Act
        var result = await forwarder.ForwardAsync(call, CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.Single(result.Content);
        var textContent = (TextToolContent)result.Content[0];
        Assert.Equal("local result", textContent.Text);
    }

    [Fact]
    public async Task ForwardAsync_SessionScopedTool_NoActiveSessions_ReturnsError()
    {
        // Arrange
        var toolRegistry = new ToolRegistry();
        var sessionManager = new SessionManager();
        var router = new SessionRouter(sessionManager);
        var forwarder = new ToolForwarder(toolRegistry, router);

        var call = new ToolCall("screenshot", null);

        // Act
        var result = await forwarder.ForwardAsync(call, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Single(result.Content);
        var textContent = (TextToolContent)result.Content[0];
        Assert.Contains("No active session", textContent.Text);
    }

    [Fact]
    public void GetTools_NoSessions_ReturnsOnlyLocalTools()
    {
        // Arrange
        var toolRegistry = new ToolRegistry();
        var emptySchema = new ToolSchema("object");
        var localDef = new ToolDefinition("local_tool", "Local", emptySchema);
        toolRegistry.Register(localDef, async (call, ct) => new ToolResult(IsError: false, Content: new[] { new TextToolContent("") }));

        var sessionManager = new SessionManager();
        var router = new SessionRouter(sessionManager);
        var forwarder = new ToolForwarder(toolRegistry, router);

        // Act
        var tools = forwarder.GetTools();

        // Assert - with no sessions, only local tools returned
        Assert.Contains(tools, t => t.Name == "local_tool");
        Assert.DoesNotContain(tools, t => t.Name == "screenshot");
    }
}
