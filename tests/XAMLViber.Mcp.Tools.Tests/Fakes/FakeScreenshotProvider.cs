using XAMLViber.Abstractions;

namespace XAMLViber.Mcp.Tools.Tests.Fakes;

public sealed class FakeScreenshotProvider : IScreenshotProvider
{
    public Func<Task<byte[]>>? OnCaptureWindow { get; set; }
    public Func<string, Task<byte[]>>? OnCaptureElement { get; set; }

    public Task<byte[]> CaptureWindowAsync(CancellationToken cancellationToken = default)
    {
        if (OnCaptureWindow != null)
            return OnCaptureWindow();

        // Return a minimal PNG byte array
        return Task.FromResult(CreateMinimalPng());
    }

    public Task<byte[]> CaptureElementAsync(string elementId, CancellationToken cancellationToken = default)
    {
        if (OnCaptureElement != null)
            return OnCaptureElement(elementId);

        return Task.FromResult(CreateMinimalPng());
    }

    private static byte[] CreateMinimalPng()
    {
        // Minimal 1x1 transparent PNG
        return new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D,
            0x49, 0x48, 0x44, 0x52, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89, 0x00, 0x00, 0x00,
            0x0A, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
            0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00, 0x00, 0x00, 0x00, 0x49,
            0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82
        };
    }
}
