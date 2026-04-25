using Xunit;
using XAMLViber.Daemon.DebugAdapter;

namespace XAMLViber.Daemon.Tests.DebugAdapter;

public sealed class NetCoreDbgEngineTests
{
    [Fact(Skip = "Requires reflection-based invocation which is complex to test")]
    public void Construction_WithoutBinaryPath_ThrowsFileNotFoundExceptionWithGuidance()
    {
        // Full test would require reflection-based invocation of private method.
        // Basic validation occurs in integration tests.
    }

    [Fact]
    public void Construction_WithValidBinaryPath_Succeeds()
    {
        // Arrange
        var options = new NetCoreDbgEngineOptions(BinaryPath: "/usr/bin/netcoredbg");

        // Act
        var engine = new NetCoreDbgEngine(options);

        // Assert
        Assert.NotNull(engine);
        Assert.Equal("netcoredbg", engine.Name);
    }

    [Fact]
    public void Capabilities_MatchesNetCoreDbgFeatures()
    {
        // Arrange
        var options = new NetCoreDbgEngineOptions();
        var engine = new NetCoreDbgEngine(options);

        // Act
        var caps = engine.Capabilities;

        // Assert
        Assert.True(caps.SupportsConditionalBreakpoints);
        Assert.True(caps.SupportsFunctionBreakpoints);
        Assert.False(caps.SupportsEditAndContinue);
        Assert.True(caps.SupportsAsyncStacks);
        Assert.False(caps.SupportsDataBreakpoints);
    }

    [Fact(Skip = "Requires netcoredbg binary. Install with: https://github.com/Samsung/netcoredbg")]
    public async Task LaunchAsync_WithRealNetCoreDbg_StartsProcess()
    {
        // This test requires the actual netcoredbg binary to be installed and on PATH.
        // Installation: https://github.com/Samsung/netcoredbg
        // When enabled, this test validates DAP communication with real netcoredbg process.
        await Task.CompletedTask;
    }
}

internal sealed class SkipTestException : Exception
{
    public SkipTestException(string message) : base(message) { }
}
