using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Daemon.BuildHost;
using XAMLViber.Mcp.Tools.Solution;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Solution;

public sealed class OpenSolutionToolTests
{
    [Fact]
    public async Task OpenSolution_InvalidPath_ReturnsError()
    {
        var solutionState = new DaemonSolutionState();
        var loader = new SolutionLoader();
        var tool = new OpenSolutionTool(loader, solutionState);

        var call = new ToolCall("open_solution", new Dictionary<string, object?> { ["path"] = "/nonexistent/path.sln" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("not found", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task OpenSolution_MissingPath_ReturnsError()
    {
        var solutionState = new DaemonSolutionState();
        var loader = new SolutionLoader();
        var tool = new OpenSolutionTool(loader, solutionState);

        var call = new ToolCall("open_solution", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Invalid argument", ((TextToolContent)result.Content[0]).Text);
    }
}
