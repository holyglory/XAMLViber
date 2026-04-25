using XAMLViber.Abstractions;

namespace XAMLViber.Daemon.Internal.RemoteAdapters;

/// <summary>
/// Remote-forwarding IXamlSource that calls tools via MCP client.
/// </summary>
internal sealed class RemoteXamlSource : IXamlSource
{
    private readonly IMcpClient _client;

    public RemoteXamlSource(IMcpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public Task<string> ReadAsync(string elementId, CancellationToken cancellationToken = default)
    {
        // M3 scope: pending hot reload phase
        throw new NotSupportedException("XAML read not yet implemented; pending M3 hot reload");
    }

    public Task<string> ReadDocumentAsync(string documentUri, CancellationToken cancellationToken = default)
    {
        // M3 scope: pending hot reload phase
        throw new NotSupportedException("Document read not yet implemented; pending M3 hot reload");
    }

    public Task WriteDocumentAsync(string documentUri, string xaml, CancellationToken cancellationToken = default)
    {
        // M3 scope: pending hot reload phase
        throw new NotSupportedException("Document write not yet implemented; pending M3 hot reload");
    }

    public Task<IReadOnlyList<string>> ListDocumentsAsync(CancellationToken cancellationToken = default)
    {
        // M3 scope: pending hot reload phase
        throw new NotSupportedException("Document listing not yet implemented; pending M3 hot reload");
    }
}
