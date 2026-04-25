using XAMLViber.Protocol.Dto;

namespace XAMLViber.Abstractions;

/// <summary>
/// Walks the platform-specific visual tree and serializes it to the shared DTO form.
/// Implementations: WpfVisualTreeInspector, MauiVisualTreeInspector.
/// </summary>
public interface IVisualTreeInspector
{
    Task<VisualTreeNode> GetRootAsync(CancellationToken cancellationToken = default);

    Task<VisualTreeNode?> GetElementAsync(string elementId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VisualTreeNode>> QueryAsync(string selector, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ElementProperty>> GetPropertiesAsync(string elementId, CancellationToken cancellationToken = default);

    Task SetPropertyAsync(string elementId, string propertyName, string? value, CancellationToken cancellationToken = default);
}
