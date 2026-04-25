using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Runtime.Maui.Shared;

public sealed class MauiVisualTreeInspector : IVisualTreeInspector
{
    public MauiVisualTreeInspector(IAppHost host) => throw new NotImplementedException();

    public Task<VisualTreeNode> GetRootAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<VisualTreeNode?> GetElementAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<VisualTreeNode>> QueryAsync(string selector, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<ElementProperty>> GetPropertiesAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task SetPropertyAsync(string elementId, string propertyName, string? value, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
