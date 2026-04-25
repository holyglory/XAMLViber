namespace XAMLViber.Abstractions;

public interface IScreenshotProvider
{
    Task<byte[]> CaptureWindowAsync(CancellationToken cancellationToken = default);

    Task<byte[]> CaptureElementAsync(string elementId, CancellationToken cancellationToken = default);
}
