using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Interaction;

public sealed class TypeTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "element_id", "text" };
    private readonly IInputSimulator _inputSimulator;

    public TypeTool(IInputSimulator inputSimulator)
    {
        _inputSimulator = inputSimulator ?? throw new ArgumentNullException(nameof(inputSimulator));
    }

    public static ToolDefinition Definition => new(
        Name: "type",
        Description: "Type text into a focused element.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["element_id"] = new ToolSchema("string", Description: "The ID of the element to type into."),
                ["text"] = new ToolSchema("string", Description: "The text to type."),
                ["clear_first"] = new ToolSchema("boolean", Description: "Clear the field before typing if true. Default: false.")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var elementId = ToolArgs.GetRequiredString(call.Arguments, "element_id");
            var text = ToolArgs.GetRequiredString(call.Arguments, "text");
            var clearFirst = ToolArgs.GetOptionalBool(call.Arguments, "clear_first") ?? false;

            if (clearFirst)
            {
                // Select all and delete
                await _inputSimulator.SendKeyAsync(elementId, "A", KeyModifiers.Control, cancellationToken).ConfigureAwait(false);
                await _inputSimulator.SendKeyAsync(elementId, "Delete", KeyModifiers.None, cancellationToken).ConfigureAwait(false);
            }

            // Type the text
            await _inputSimulator.TypeTextAsync(elementId, text, cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent($"Typed {text.Length} chars into {elementId}") });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to type text: {ex.Message}") });
        }
    }
}
