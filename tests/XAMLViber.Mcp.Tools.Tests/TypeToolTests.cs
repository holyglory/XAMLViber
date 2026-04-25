using Xunit;
using XAMLViber.Mcp.Tools.Interaction;
using XAMLViber.Mcp.Tools.Tests.Fakes;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests;

public sealed class TypeToolTests
{
    [Fact]
    public async Task Type_Dispatches_To_Input_Simulator()
    {
        var fake = new FakeInputSimulator();
        var tool = new TypeTool(fake);

        var call = new ToolCall("type", new Dictionary<string, object?>
        {
            ["element_id"] = "textbox1",
            ["text"] = "hello"
        });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        var textContent = (TextToolContent)result.Content[0];
        Assert.Contains("5 chars", textContent.Text); // "hello" is 5 chars
        Assert.Single(fake.ActionLog);
        Assert.Equal(("type_text", "textbox1"), fake.ActionLog[0]);
    }

    [Fact]
    public async Task Type_With_Clear_First_Sends_Select_All_Delete()
    {
        var fake = new FakeInputSimulator();
        var tool = new TypeTool(fake);

        var call = new ToolCall("type", new Dictionary<string, object?>
        {
            ["element_id"] = "textbox1",
            ["text"] = "hello",
            ["clear_first"] = true
        });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(3, fake.ActionLog.Count);
        Assert.Equal(("send_key", "textbox1"), fake.ActionLog[0]); // Ctrl+A
        Assert.Equal(("send_key", "textbox1"), fake.ActionLog[1]); // Delete
        Assert.Equal(("type_text", "textbox1"), fake.ActionLog[2]); // Type text
    }

    [Fact]
    public async Task Type_Returns_Error_When_Element_Id_Missing()
    {
        var fake = new FakeInputSimulator();
        var tool = new TypeTool(fake);

        var call = new ToolCall("type", new Dictionary<string, object?> { ["text"] = "hello" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Invalid argument", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Type_Returns_Error_When_Text_Missing()
    {
        var fake = new FakeInputSimulator();
        var tool = new TypeTool(fake);

        var call = new ToolCall("type", new Dictionary<string, object?> { ["element_id"] = "textbox1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Invalid argument", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Type_Returns_Error_When_Input_Simulator_Throws()
    {
        var fake = new FakeInputSimulator
        {
            OnTypeText = (elementId, _) => throw new InvalidOperationException("Type failed")
        };
        var tool = new TypeTool(fake);

        var call = new ToolCall("type", new Dictionary<string, object?>
        {
            ["element_id"] = "textbox1",
            ["text"] = "hello"
        });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Type failed", ((TextToolContent)result.Content[0]).Text);
    }
}
