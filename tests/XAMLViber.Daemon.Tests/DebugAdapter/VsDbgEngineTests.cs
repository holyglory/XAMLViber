using Xunit;
using XAMLViber.Daemon.DebugAdapter;

namespace XAMLViber.Daemon.Tests.DebugAdapter;

public sealed class VsDbgEngineTests
{
    [Fact]
    public void Construction_WithNullPath_ThrowsFileNotFoundException()
    {
        // Arrange & Act & Assert
        var options = new VsDbgEngineOptions(BinaryPath: null!);
        var ex = Assert.Throws<FileNotFoundException>(() => new VsDbgEngine(options));

        Assert.Contains("vsdbg", ex.Message);
        Assert.Contains("does not ship", ex.Message);
    }

    [Fact]
    public void Construction_WithNonExistentPath_ThrowsFileNotFoundException()
    {
        // Arrange & Act & Assert
        var options = new VsDbgEngineOptions(BinaryPath: "/nonexistent/path/to/vsdbg");
        var ex = Assert.Throws<FileNotFoundException>(() => new VsDbgEngine(options));

        Assert.Contains("not found", ex.Message);
        Assert.Contains("does not ship", ex.Message);
    }

    [Fact]
    public void Construction_WithValidPath_Succeeds()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var options = new VsDbgEngineOptions(BinaryPath: tempFile);

            // Act
            var engine = new VsDbgEngine(options);

            // Assert
            Assert.NotNull(engine);
            Assert.Equal("vsdbg", engine.Name);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void Capabilities_IncludesEditAndContinue()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            var options = new VsDbgEngineOptions(BinaryPath: tempFile);
            var engine = new VsDbgEngine(options);

            // Act
            var caps = engine.Capabilities;

            // Assert
            Assert.True(caps.SupportsConditionalBreakpoints);
            Assert.True(caps.SupportsFunctionBreakpoints);
            Assert.True(caps.SupportsEditAndContinue);
            Assert.True(caps.SupportsAsyncStacks);
            Assert.True(caps.SupportsDataBreakpoints);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}
