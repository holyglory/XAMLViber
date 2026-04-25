using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Lifecycle;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Lifecycle;

public sealed class StopToolTests
{
    [Fact]
    public async Task Stop_InvalidKey_ReturnsError()
    {
        var processRegistry = new RunningProcessRegistry();
        var tool = new StopTool(processRegistry);

        var call = new ToolCall("stop", new Dictionary<string, object?> { ["key"] = "nonexistent" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("No running process found", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Stop_MissingKey_ReturnsError()
    {
        var processRegistry = new RunningProcessRegistry();
        var tool = new StopTool(processRegistry);

        var call = new ToolCall("stop", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Invalid argument", ((TextToolContent)result.Content[0]).Text);
    }
}
