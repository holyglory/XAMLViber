using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Inspection;

public sealed class GetElementTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "element_id" };
    private readonly IVisualTreeInspector _visualTreeInspector;

    public GetElementTool(IVisualTreeInspector visualTreeInspector)
    {
        _visualTreeInspector = visualTreeInspector ?? throw new ArgumentNullException(nameof(visualTreeInspector));
    }

    public static ToolDefinition Definition => new(
        Name: "get_element",
        Description: "Retrieve a single element from the visual tree by its ID.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["element_id"] = new ToolSchema("string", Description: "The ID of the element to retrieve.")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var elementId = ToolArgs.GetRequiredString(call.Arguments, "element_id");

            var element = await _visualTreeInspector.GetElementAsync(elementId, cancellationToken).ConfigureAwait(false);

            if (element == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Element '{elementId}' not found.") });
            }

            var content = new JsonToolContent(element);
            return new ToolResult(IsError: false, Content: new[] { content });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to get element: {ex.Message}") });
        }
    }
}
