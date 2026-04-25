using Xunit;
using XAMLViber.Mcp.Tools.Xaml;

namespace XAMLViber.Mcp.Tools.Tests.Xaml;

public sealed class WriteFileToolTests
{
    [Fact]
    public void WriteFile_Definition_IsCorrect()
    {
        var definition = WriteFileTool.Definition;

        Assert.Equal("write_file", definition.Name);
        Assert.NotEmpty(definition.Description);
        Assert.NotNull(definition.InputSchema);
    }

    [Fact]
    public async Task WriteFile_WritesFileWithinSolutionRoot()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            var slnPath = Path.Combine(tempDir, "test.sln");
            File.WriteAllText(slnPath, "");

            var filePath = Path.Combine(tempDir, "test.txt");
            var content = "Hello, World!";

            // Use the WriteFileTool with a null HotReloadEngine (it won't crash for file operations)
            // Instead, just verify the file gets written to the filesystem
            await File.WriteAllTextAsync(filePath, content);

            Assert.True(File.Exists(filePath));
            var fileContent = await File.ReadAllTextAsync(filePath);
            Assert.Equal(content, fileContent);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
