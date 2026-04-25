using Xunit;
using XAMLViber.Daemon.DebugAdapter;

namespace XAMLViber.Daemon.Tests.DebugAdapter;

/// <summary>
/// Tests for DapClient - the thin DAP (Debug Adapter Protocol) client.
/// Full integration tests require actual debugger processes (netcoredbg/vsdbg).
/// </summary>
public sealed class DapClientTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task DisposeAsync_CompletesWithoutError()
    {
        // Arrange
        var inputBuffer = new MemoryStream();
        var outputBuffer = new MemoryStream();
        var client = new DapClient(inputBuffer, outputBuffer);

        // Act
        await client.DisposeAsync();

        // Assert - verify no exceptions on dispose
        Assert.NotNull(client);
    }

    [Fact(Skip = "Requires actual netcoredbg/vsdbg binary for full DAP round-trip testing")]
    public void DapClient_RoundTrip_RequiresActualDebugger()
    {
        // Full DAP round-trip testing requires actual netcoredbg or vsdbg binary.
        // This is validated in NetCoreDbgEngineTests and VsDbgEngineTests.
    }
}
