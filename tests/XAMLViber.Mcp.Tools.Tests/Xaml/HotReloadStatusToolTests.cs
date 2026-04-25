using Xunit;
using XAMLViber.Mcp.Tools.Xaml;

namespace XAMLViber.Mcp.Tools.Tests.Xaml;

public sealed class HotReloadStatusToolTests
{
    [Fact]
    public void HotReloadStatus_Definition_IsCorrect()
    {
        var definition = HotReloadStatusTool.Definition;

        Assert.Equal("hot_reload_status", definition.Name);
        Assert.NotEmpty(definition.Description);
        Assert.NotNull(definition.InputSchema);
    }
}
