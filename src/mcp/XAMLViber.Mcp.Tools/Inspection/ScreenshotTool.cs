using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Inspection;

public sealed class ScreenshotTool : IMcpTool
{
    private readonly IScreenshotProvider _screenshotProvider;

    public ScreenshotTool(IScreenshotProvider screenshotProvider)
    {
        _screenshotProvider = screenshotProvider ?? throw new ArgumentNullException(nameof(screenshotProvider));
    }

    public static ToolDefinition Definition => new(
        Name: "screenshot",
        Description: "Capture a screenshot of the entire window or a specific element.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["element_id"] = new ToolSchema("string", Description: "Optional element ID to capture; if null, captures the entire window."),
                ["format"] = new ToolSchema("string", Description: "Image format: 'png' or 'jpeg'. Default: 'png'.")
            },
            Required: new List<string>()));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var elementId = ToolArgs.GetOptionalString(call.Arguments, "element_id");
            var format = ToolArgs.GetOptionalString(call.Arguments, "format") ?? "png";

            byte[] imageBytes;
            if (string.IsNullOrEmpty(elementId))
            {
                imageBytes = await _screenshotProvider.CaptureWindowAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                imageBytes = await _screenshotProvider.CaptureElementAsync(elementId, cancellationToken).ConfigureAwait(false);
            }

            var mimeType = format.ToLowerInvariant() switch
            {
                "jpeg" => "image/jpeg",
                "jpg" => "image/jpeg",
                _ => "image/png"
            };

            var base64Data = Convert.ToBase64String(imageBytes);
            var content = new ImageToolContent(mimeType, base64Data);

            return new ToolResult(IsError: false, Content: new[] { content });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to capture screenshot: {ex.Message}") });
        }
    }
}
