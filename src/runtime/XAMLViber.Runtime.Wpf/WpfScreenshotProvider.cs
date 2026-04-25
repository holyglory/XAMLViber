using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XAMLViber.Abstractions;

#pragma warning disable CA1822

namespace XAMLViber.Runtime.Wpf;

public sealed class WpfScreenshotProvider : IScreenshotProvider
{
    private readonly IAppHost _host;

    public WpfScreenshotProvider(IAppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public async Task<byte[]> CaptureWindowAsync(CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync(async () =>
        {
            var mainWindow = _host.GetMainWindow() as Window;
            if (mainWindow == null)
            {
                return Array.Empty<byte>();
            }

            var width = (int)mainWindow.ActualWidth;
            var height = (int)mainWindow.ActualHeight;

            if (width <= 0 || height <= 0)
            {
                width = 800;
                height = 600;
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(mainWindow);

            return EncodePng(bitmap);
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<byte[]> CaptureElementAsync(string elementId, CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync(async () =>
        {
            var mainWindow = _host.GetMainWindow() as DependencyObject;
            if (mainWindow == null)
            {
                return Array.Empty<byte>();
            }

            var element = FindElementById(mainWindow, elementId) as UIElement;
            if (element == null)
            {
                return Array.Empty<byte>();
            }

            var width = (int)element.DesiredSize.Width;
            var height = (int)element.DesiredSize.Height;

            if (width <= 0 || height <= 0)
            {
                width = 200;
                height = 200;
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);

            return EncodePng(bitmap);
        }, cancellationToken).ConfigureAwait(false);
    }

    private byte[] EncodePng(RenderTargetBitmap bitmap)
    {
        using var stream = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(stream);
        return stream.ToArray();
    }

    private DependencyObject? FindElementById(DependencyObject root, string elementId)
    {
        if (root is FrameworkElement fe && fe.Name == elementId)
        {
            return root;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            var result = FindElementById(child, elementId);
            if (result != null) return result;
        }

        return null;
    }
}
