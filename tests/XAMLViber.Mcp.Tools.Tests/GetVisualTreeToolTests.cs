using Xunit;
using XAMLViber.Mcp.Tools.Inspection;
using XAMLViber.Mcp.Tools.Tests.Fakes;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests;

public sealed class GetVisualTreeToolTests
{
    [Fact]
    public async Task Get_Visual_Tree_Root_Returns_Tree()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetVisualTreeTool(fake);

        var call = new ToolCall("get_visual_tree", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        var jsonContent = (JsonToolContent)result.Content[0];
        Assert.IsType<VisualTreeNode>(jsonContent.Value);
    }

    [Fact]
    public async Task Get_Visual_Tree_With_Max_Depth_Prunes_Tree()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetVisualTreeTool(fake);

        var call = new ToolCall("get_visual_tree", new Dictionary<string, object?> { ["max_depth"] = 0 });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        var jsonContent = (JsonToolContent)result.Content[0];
        var node = (VisualTreeNode)jsonContent.Value;
        Assert.Empty(node.Children); // Depth 0 means no children
    }

    [Fact]
    public async Task Get_Visual_Tree_Root_Id_Specifies_Starting_Element()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetVisualTreeTool(fake);

        var call = new ToolCall("get_visual_tree", new Dictionary<string, object?> { ["root_id"] = "button1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        var jsonContent = (JsonToolContent)result.Content[0];
        var node = (VisualTreeNode)jsonContent.Value;
        Assert.Equal("button1", node.Id);
    }

    [Fact]
    public async Task Get_Visual_Tree_Returns_Error_When_Root_Not_Found()
    {
        var fake = new FakeVisualTreeInspector();
        var tool = new GetVisualTreeTool(fake);

        var call = new ToolCall("get_visual_tree", new Dictionary<string, object?> { ["root_id"] = "nonexistent" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("not found", ((TextToolContent)result.Content[0]).Text);
    }

    [Fact]
    public async Task Get_Visual_Tree_Returns_Error_When_Inspector_Throws()
    {
        var fake = new FakeVisualTreeInspector
        {
            OnGetRoot = () => throw new InvalidOperationException("Inspector error")
        };
        var tool = new GetVisualTreeTool(fake);

        var call = new ToolCall("get_visual_tree", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Inspector error", ((TextToolContent)result.Content[0]).Text);
    }
}
