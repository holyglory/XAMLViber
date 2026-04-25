namespace XAMLViber.Abstractions;

/// <summary>
/// In-process receiver for hot-reload payloads pushed by the daemon.
/// </summary>
public interface IHotReloadClient
{
    Task ApplyXamlAsync(string documentUri, string xaml, CancellationToken cancellationToken = default);

    Task ApplyMetadataUpdateAsync(byte[] metadataDelta, byte[] ilDelta, byte[] pdbDelta, CancellationToken cancellationToken = default);

    event EventHandler<HotReloadAppliedEventArgs>? Applied;
}

public sealed class HotReloadAppliedEventArgs : EventArgs
{
    public required IReadOnlyList<string> ChangedFiles { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
}
