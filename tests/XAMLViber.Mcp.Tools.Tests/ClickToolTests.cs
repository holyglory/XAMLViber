using Xunit;
using XAMLViber.Mcp.Tools.Interaction;
using XAMLViber.Mcp.Tools.Tests.Fakes;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests;

public sealed class ClickToolTests
{
    [Fact]
    public async Task Click_Left_Dispatches_To_Input_Simulator()
    {
        var fake = new FakeInputSimulator();
        var tool = new ClickTool(fake);

        var call = new ToolCall("click", new Dictionary<string, object?> { ["element_id"] = "button1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        Assert.Equal("Clicked: button1", ((TextToolContent)result.Content[0]).Text);
        Assert.Single(fake.ActionLog);
        Assert.Equal(("click", "button1"), fake.ActionLog[0]);
    }

    [Fact]
    public async Task Click_Right_Dispatches_To_Input_Simulator()
    {
        var fake = new FakeInputSimulator();
        var tool = new ClickTool(fake);

        var call = new ToolCall("click", new Dictionary<string, object?>
        {
            ["element_id"] = "button1",
            ["button"] = "right"
        });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(fake.ActionLog);
        Assert.Equal(("right_click", "button1"), fake.ActionLog[0]);
    }

    [Fact]
    public async Task Click_Double_Dispatches_To_Input_Simulator()
    {
        var fake = new FakeInputSimulator();
        var tool = new ClickTool(fake);

        var call = new ToolCall("click", new Dictionary<string, object?>
        {
            ["element_id"] = "button1",
            ["double"] = true
        });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(fake.ActionLog);
        Assert.Equal(("double_click", "button1"), fake.ActionLog[0]);
    }

    [Fact]
    public async Task Click_Returns_Error_When_Element_Id_Missing()
    {
        var fake = new FakeInputSimulator();
        var tool = new ClickTool(fake);

        var call = new ToolCall("click", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Single(result.Content);
        var errorText = ((TextToolContent)result.Content[0]).Text;
        Assert.Contains("Invalid argument", errorText);
    }

    [Fact]
    public async Task Click_Returns_Error_When_Input_Simulator_Throws()
    {
        var fake = new FakeInputSimulator
        {
            OnClick = (elementId, _) => throw new InvalidOperationException("Simulator error")
        };
        var tool = new ClickTool(fake);

        var call = new ToolCall("click", new Dictionary<string, object?> { ["element_id"] = "button1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Single(result.Content);
        Assert.Contains("Simulator error", ((TextToolContent)result.Content[0]).Text);
    }
}
