using XAMLViber.Abstractions;

namespace XAMLViber.Daemon.Internal.RemoteAdapters;

/// <summary>
/// Remote-forwarding IHotReloadClient that calls tools via MCP client.
/// </summary>
internal sealed class RemoteHotReloadClient : IHotReloadClient
{
    private readonly IMcpClient _client;

    public event EventHandler<HotReloadAppliedEventArgs>? Applied;

    public RemoteHotReloadClient(IMcpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public Task ApplyXamlAsync(string documentUri, string xaml, CancellationToken cancellationToken = default)
    {
        // M3 scope: hot reload not yet implemented
        throw new NotSupportedException("XAML hot reload not yet implemented; pending M3");
    }

    public Task ApplyMetadataUpdateAsync(byte[] metadataDelta, byte[] ilDelta, byte[] pdbDelta, CancellationToken cancellationToken = default)
    {
        // M3 scope: hot reload not yet implemented
        throw new NotSupportedException("Metadata update not yet implemented; pending M3");
    }
}
