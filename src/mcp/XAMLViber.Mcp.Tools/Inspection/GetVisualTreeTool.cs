using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Inspection;

public sealed class GetVisualTreeTool : IMcpTool
{
    private readonly IVisualTreeInspector _visualTreeInspector;

    public GetVisualTreeTool(IVisualTreeInspector visualTreeInspector)
    {
        _visualTreeInspector = visualTreeInspector ?? throw new ArgumentNullException(nameof(visualTreeInspector));
    }

    public static ToolDefinition Definition => new(
        Name: "get_visual_tree",
        Description: "Retrieve the visual tree starting from the root or a specific element, optionally pruning to a maximum depth.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["root_id"] = new ToolSchema("string", Description: "Optional element ID to use as the root; if null, retrieves the window root."),
                ["max_depth"] = new ToolSchema("integer", Description: "Optional maximum depth to traverse; if null, returns the entire tree.")
            },
            Required: new List<string>()));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var rootId = ToolArgs.GetOptionalString(call.Arguments, "root_id");
            var maxDepth = ToolArgs.GetOptionalInt(call.Arguments, "max_depth");

            VisualTreeNode root;
            if (string.IsNullOrEmpty(rootId))
            {
                root = await _visualTreeInspector.GetRootAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var element = await _visualTreeInspector.GetElementAsync(rootId, cancellationToken).ConfigureAwait(false);
                if (element == null)
                {
                    return new ToolResult(
                        IsError: true,
                        Content: new ToolContent[] { new TextToolContent($"Root element '{rootId}' not found.") });
                }
                root = element;
            }

            var prunedRoot = maxDepth.HasValue ? PruneTree(root, maxDepth.Value) : root;

            var content = new JsonToolContent(prunedRoot);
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
                Content: new ToolContent[] { new TextToolContent($"Failed to get visual tree: {ex.Message}") });
        }
    }

    private static VisualTreeNode PruneTree(VisualTreeNode node, int maxDepth)
    {
        if (maxDepth <= 0)
        {
            return new VisualTreeNode(
                Id: node.Id,
                TypeName: node.TypeName,
                Name: node.Name,
                AutomationId: node.AutomationId,
                Bounds: node.Bounds,
                IsVisible: node.IsVisible,
                IsEnabled: node.IsEnabled,
                Children: Array.Empty<VisualTreeNode>(),
                Attributes: node.Attributes);
        }

        var prunedChildren = node.Children
            .Select(child => PruneTree(child, maxDepth - 1))
            .ToList();

        return new VisualTreeNode(
            Id: node.Id,
            TypeName: node.TypeName,
            Name: node.Name,
            AutomationId: node.AutomationId,
            Bounds: node.Bounds,
            IsVisible: node.IsVisible,
            IsEnabled: node.IsEnabled,
            Children: prunedChildren,
            Attributes: node.Attributes);
    }
}
