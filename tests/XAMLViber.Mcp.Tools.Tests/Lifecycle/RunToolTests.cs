using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Daemon.BuildHost;
using XAMLViber.Mcp.Tools.Lifecycle;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Lifecycle;

public sealed class RunToolTests
{
    [Fact]
    public async Task Run_NoSolution_ReturnsError()
    {
        var solutionState = new DaemonSolutionState();
        var buildRunner = new BuildRunner();
        var processRegistry = new RunningProcessRegistry();
        var tool = new RunTool(buildRunner, solutionState, processRegistry);

        var call = new ToolCall("run", new Dictionary<string, object?> { ["project_path"] = "/proj1.csproj" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("No solution opened", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Run_MissingProjectPath_ReturnsError()
    {
        var solutionState = new DaemonSolutionState();
        var buildRunner = new BuildRunner();
        var processRegistry = new RunningProcessRegistry();
        var tool = new RunTool(buildRunner, solutionState, processRegistry);

        var call = new ToolCall("run", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Invalid argument", ((TextToolContent)result.Content[0]).Text);
    }
}
