using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Maui.Shared;

public sealed class MauiScreenshotProvider : IScreenshotProvider
{
    public MauiScreenshotProvider(IAppHost host) => throw new NotImplementedException();

    public Task<byte[]> CaptureWindowAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<byte[]> CaptureElementAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
