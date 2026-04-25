using Xunit;
using XAMLViber.Mcp.Tools.Inspection;
using XAMLViber.Mcp.Tools.Tests.Fakes;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests;

public sealed class ScreenshotToolTests
{
    [Fact]
    public async Task Screenshot_Window_Returns_Image()
    {
        var fake = new FakeScreenshotProvider();
        var tool = new ScreenshotTool(fake);

        var call = new ToolCall("screenshot", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        var imageContent = (ImageToolContent)result.Content[0];
        Assert.Equal("image/png", imageContent.MimeType);
        Assert.NotEmpty(imageContent.Base64Data);
    }

    [Fact]
    public async Task Screenshot_Element_Returns_Image()
    {
        var fake = new FakeScreenshotProvider();
        var tool = new ScreenshotTool(fake);

        var call = new ToolCall("screenshot", new Dictionary<string, object?> { ["element_id"] = "button1" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        var imageContent = (ImageToolContent)result.Content[0];
        Assert.Equal("image/png", imageContent.MimeType);
    }

    [Fact]
    public async Task Screenshot_Jpeg_Format()
    {
        var fake = new FakeScreenshotProvider();
        var tool = new ScreenshotTool(fake);

        var call = new ToolCall("screenshot", new Dictionary<string, object?> { ["format"] = "jpeg" });
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        var imageContent = (ImageToolContent)result.Content[0];
        Assert.Equal("image/jpeg", imageContent.MimeType);
    }

    [Fact]
    public async Task Screenshot_Returns_Error_When_Provider_Throws()
    {
        var fake = new FakeScreenshotProvider
        {
            OnCaptureWindow = () => throw new InvalidOperationException("Capture failed")
        };
        var tool = new ScreenshotTool(fake);

        var call = new ToolCall("screenshot", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Contains("Capture failed", ((TextToolContent)result.Content[0]).Text);
    }
}
