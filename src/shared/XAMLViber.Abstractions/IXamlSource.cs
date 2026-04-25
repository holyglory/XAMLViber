namespace XAMLViber.Abstractions;

/// <summary>
/// Reads (and, where supported, writes) the live XAML source backing elements in the running app.
/// </summary>
public interface IXamlSource
{
    Task<string> ReadAsync(string elementId, CancellationToken cancellationToken = default);

    Task<string> ReadDocumentAsync(string documentUri, CancellationToken cancellationToken = default);

    Task WriteDocumentAsync(string documentUri, string xaml, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListDocumentsAsync(CancellationToken cancellationToken = default);
}
