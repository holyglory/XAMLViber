namespace XAMLViber.Protocol.Dto;

/// <summary>
/// Serialized snapshot of one element in the visual tree.
/// </summary>
public sealed record VisualTreeNode(
    string Id,
    string TypeName,
    string? Name,
    string? AutomationId,
    Rect Bounds,
    bool IsVisible,
    bool IsEnabled,
    IReadOnlyList<VisualTreeNode> Children,
    IReadOnlyDictionary<string, string>? Attributes = null);

public readonly record struct Rect(double X, double Y, double Width, double Height);
