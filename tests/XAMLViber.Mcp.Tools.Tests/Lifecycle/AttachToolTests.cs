using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Lifecycle;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Lifecycle;

public sealed class AttachToolTests
{
    [Fact]
    public async Task Attach_MissingEndpoint_ReturnsError()
    {
        var sessionManager = new SessionManager();
        var tool = new AttachTool(sessionManager);

        var call = new ToolCall("attach", new Dictionary<string, object?> { ["token"] = "test-token" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("endpoint", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Attach_MissingToken_ReturnsError()
    {
        var sessionManager = new SessionManager();
        var tool = new AttachTool(sessionManager);

        var call = new ToolCall("attach", new Dictionary<string, object?> { ["endpoint"] = "ws://localhost:9999" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("token", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Attach_InvalidUri_ReturnsError()
    {
        var sessionManager = new SessionManager();
        var tool = new AttachTool(sessionManager);

        var call = new ToolCall("attach", new Dictionary<string, object?>
        {
            ["endpoint"] = "not-a-uri",
            ["token"] = "test-token"
        });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Invalid endpoint URI", ((TextToolContent)result.Content[0]).Text);
    }
}
