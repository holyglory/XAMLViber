using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Maui.Shared;

public sealed class MauiXamlSource : IXamlSource
{
    public MauiXamlSource(IAppHost host) => throw new NotImplementedException();

    public Task<string> ReadAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<string> ReadDocumentAsync(string documentUri, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task WriteDocumentAsync(string documentUri, string xaml, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<string>> ListDocumentsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
