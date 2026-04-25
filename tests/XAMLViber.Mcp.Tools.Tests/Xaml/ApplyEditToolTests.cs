using Xunit;
using XAMLViber.Mcp.Tools.Xaml;

namespace XAMLViber.Mcp.Tools.Tests.Xaml;

public sealed class ApplyEditToolTests
{
    [Fact]
    public void ApplyEdit_Definition_IsCorrect()
    {
        var definition = ApplyEditTool.Definition;

        Assert.Equal("apply_edit", definition.Name);
        Assert.NotEmpty(definition.Description);
        Assert.NotNull(definition.InputSchema);
    }
}
