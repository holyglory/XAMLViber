using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Solution;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Solution;

public sealed class ListProjectsToolTests
{
    [Fact]
    public async Task ListProjects_NoSolution_ReturnsError()
    {
        var solutionState = new DaemonSolutionState();
        var tool = new ListProjectsTool(solutionState);

        var call = new ToolCall("list_projects", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("No solution opened", ((TextToolContent)result.Content[0]).Text);
    }
}
