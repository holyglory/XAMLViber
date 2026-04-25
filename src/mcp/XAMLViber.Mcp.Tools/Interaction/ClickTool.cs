using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Interaction;

public sealed class ClickTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "element_id" };
    private readonly IInputSimulator _inputSimulator;

    public ClickTool(IInputSimulator inputSimulator)
    {
        _inputSimulator = inputSimulator ?? throw new ArgumentNullException(nameof(inputSimulator));
    }

    public static ToolDefinition Definition => new(
        Name: "click",
        Description: "Click an element in the running application.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["element_id"] = new ToolSchema("string", Description: "The ID of the element to click."),
                ["button"] = new ToolSchema("string", Description: "Mouse button: 'left', 'right', or 'middle'. Default: 'left'."),
                ["double"] = new ToolSchema("boolean", Description: "Double-click if true; single-click if false. Default: false.")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var elementId = ToolArgs.GetRequiredString(call.Arguments, "element_id");
            var button = ToolArgs.GetOptionalString(call.Arguments, "button") ?? "left";
            var double_ = ToolArgs.GetOptionalBool(call.Arguments, "double") ?? false;

            if (double_)
            {
                await _inputSimulator.DoubleClickAsync(elementId, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                switch (button.ToLowerInvariant())
                {
                    case "right":
                        await _inputSimulator.RightClickAsync(elementId, cancellationToken).ConfigureAwait(false);
                        break;
                    case "middle":
                        // Middle-click: simulate via scroll wheel click (if supported) or use click as fallback
                        // For now, we'll use click for left (default behavior)
                        await _inputSimulator.ClickAsync(elementId, cancellationToken).ConfigureAwait(false);
                        break;
                    case "left":
                    default:
                        await _inputSimulator.ClickAsync(elementId, cancellationToken).ConfigureAwait(false);
                        break;
                }
            }

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent($"Clicked: {elementId}") });
        }
        catch (ArgumentException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Invalid argument: {ex.Message}") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to click element: {ex.Message}") });
        }
    }
}
