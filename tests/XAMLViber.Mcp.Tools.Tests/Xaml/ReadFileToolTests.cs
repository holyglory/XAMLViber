using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Xaml;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Xaml;

public sealed class ReadFileToolTests
{
    [Fact]
    public async Task ReadFile_ReadsFileWithinSolutionRoot()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            var slnPath = Path.Combine(tempDir, "test.sln");
            File.WriteAllText(slnPath, "");

            var filePath = Path.Combine(tempDir, "test.txt");
            var content = "Hello, World!";
            File.WriteAllText(filePath, content);

            var solutionState = new DaemonSolutionState { SolutionPath = slnPath };
            var tool = new ReadFileTool(solutionState);

            var call = new ToolCall("read_file", new Dictionary<string, object?> { ["path"] = filePath });
            var result = await tool.ExecuteAsync(call, CancellationToken.None);

            Assert.False(result.IsError);
            Assert.Single(result.Content);
            var text = ((TextToolContent)result.Content[0]).Text;
            Assert.Equal(content, text);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ReadFile_RejectsPathOutsideSolutionRoot()
    {
        var tempDir1 = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var tempDir2 = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir1);
        Directory.CreateDirectory(tempDir2);

        try
        {
            var slnPath = Path.Combine(tempDir1, "test.sln");
            File.WriteAllText(slnPath, "");

            var outsideFile = Path.Combine(tempDir2, "outside.txt");
            File.WriteAllText(outsideFile, "outside");

            var solutionState = new DaemonSolutionState { SolutionPath = slnPath };
            var tool = new ReadFileTool(solutionState);

            var call = new ToolCall("read_file", new Dictionary<string, object?> { ["path"] = outsideFile });
            var result = await tool.ExecuteAsync(call, CancellationToken.None);

            Assert.True(result.IsError);
            var errorText = ((TextToolContent)result.Content[0]).Text;
            Assert.Contains("outside the open solution", errorText);
        }
        finally
        {
            if (Directory.Exists(tempDir1))
                Directory.Delete(tempDir1, recursive: true);
            if (Directory.Exists(tempDir2))
                Directory.Delete(tempDir2, recursive: true);
        }
    }

    [Fact]
    public async Task ReadFile_ReturnsErrorWhenFileDoesNotExist()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            var slnPath = Path.Combine(tempDir, "test.sln");
            File.WriteAllText(slnPath, "");

            var missingFile = Path.Combine(tempDir, "missing.txt");

            var solutionState = new DaemonSolutionState { SolutionPath = slnPath };
            var tool = new ReadFileTool(solutionState);

            var call = new ToolCall("read_file", new Dictionary<string, object?> { ["path"] = missingFile });
            var result = await tool.ExecuteAsync(call, CancellationToken.None);

            Assert.True(result.IsError);
            var errorText = ((TextToolContent)result.Content[0]).Text;
            Assert.Contains("File not found", errorText);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ReadFile_ReturnsErrorWhenNoSolutionIsOpen()
    {
        var solutionState = new DaemonSolutionState { SolutionPath = null };
        var tool = new ReadFileTool(solutionState);

        var call = new ToolCall("read_file", new Dictionary<string, object?> { ["path"] = "/some/path" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        var errorText = ((TextToolContent)result.Content[0]).Text;
        Assert.Contains("No solution is currently open", errorText);
    }
}
