using Xunit;
using XAMLViber.Mcp.Tools.Diagnostics;

namespace XAMLViber.Mcp.Tools.Tests.Diagnostics;

public class EventPipeToolsTests
{
    [Fact(Skip = "Requires live process with DiagnosticsClient support; cannot run in unit test environment")]
    public async Task HeapDumpTool_Captures_Heap()
    {
        // This test would require:
        // 1. A running target process with the correct .NET runtime
        // 2. Proper permissions to invoke DiagnosticsClient
        // 3. Platform-specific EventPipe support (Windows/Linux/macOS)
        //
        // Skipping for now; integration tests on host platforms will verify.
        await Task.CompletedTask;
    }

    [Fact(Skip = "Requires live process with DiagnosticsClient support; cannot run in unit test environment")]
    public async Task CpuTraceTool_Collects_Trace()
    {
        // This test would require:
        // 1. A running target process with the correct .NET runtime
        // 2. Proper permissions to invoke DiagnosticsClient
        // 3. Platform-specific EventPipe support (Windows/Linux/macOS)
        //
        // Skipping for now; integration tests on host platforms will verify.
        await Task.CompletedTask;
    }

    [Fact]
    public void HeapDumpTool_Definition_Has_Correct_Name()
    {
        Assert.Equal("heap_dump", HeapDumpTool.Definition.Name);
    }

    [Fact]
    public void CpuTraceTool_Definition_Has_Correct_Name()
    {
        Assert.Equal("cpu_trace", CpuTraceTool.Definition.Name);
    }
}
