using System.Windows;
using Xunit;

namespace XAMLViber.Runtime.Wpf.Tests;

public sealed class WpfScreenshotProviderTests
{
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    [Fact(Skip = "Requires Windows runtime — run on Windows host")]
    public async Task CaptureWindowAsync_Returns_PNG_Bytes()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            var window = new Window { Name = "TestWindow", Width = 300, Height = 200 };
            window.Show();

            var host = new WpfAppHost();
            var provider = new WpfScreenshotProvider(host);

            var bytes = await provider.CaptureWindowAsync();

            Assert.NotEmpty(bytes);
            Assert.True(bytes.Length >= PngSignature.Length);

            // Check PNG signature
            for (int i = 0; i < PngSignature.Length; i++)
            {
                Assert.Equal(PngSignature[i], bytes[i]);
            }

            window.Close();
        });
    }
}
