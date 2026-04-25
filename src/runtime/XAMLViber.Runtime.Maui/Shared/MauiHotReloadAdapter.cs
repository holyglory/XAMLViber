using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Maui.Shared;

public sealed class MauiHotReloadAdapter : IHotReloadClient
{
    public MauiHotReloadAdapter(IAppHost host) => throw new NotImplementedException();

    public event EventHandler<HotReloadAppliedEventArgs>? Applied;

    public Task ApplyXamlAsync(string documentUri, string xaml, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task ApplyMetadataUpdateAsync(byte[] metadataDelta, byte[] ilDelta, byte[] pdbDelta, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
