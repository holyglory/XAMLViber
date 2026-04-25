using Xunit;
using XAMLViber.Mcp.Tools.Inspection;
using XAMLViber.Mcp.Tools.Tests.Fakes;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests;

public sealed class GetElementToolTests
{
    [Fact]
    public async Task Get_Element_Returns_Node()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetElementTool(fake);

        var call = new ToolCall("get_element", new Dictionary<string, object?> { ["element_id"] = "button1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        var jsonContent = (JsonToolContent)result.Content[0];
        Assert.NotNull(jsonContent.Value);
    }

    [Fact]
    public async Task Get_Element_Returns_Error_When_Not_Found()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetElementTool(fake);

        var call = new ToolCall("get_element", new Dictionary<string, object?> { ["element_id"] = "nonexistent" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Single(result.Content);
        Assert.Contains("not found", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Get_Element_Returns_Error_When_Element_Id_Missing()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetElementTool(fake);

        var call = new ToolCall("get_element", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Single(result.Content);
        Assert.Contains("Invalid argument", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Get_Element_Returns_Error_When_Inspector_Throws()
    {
        var fake = new FakeVisualTreeInspector
        {
            OnGetElement = (elementId) => throw new InvalidOperationException("Inspector error")
        };
        var tool = new GetElementTool(fake);

        var call = new ToolCall("get_element", new Dictionary<string, object?> { ["element_id"] = "button1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Inspector error", ((TextToolContent)result.Content[0]).Text);
    }
}
