using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using XAMLViber.Abstractions;

#pragma warning disable CA1310, CA1822

namespace XAMLViber.Runtime.Wpf;

public sealed class WpfXamlSource : IXamlSource
{
    private readonly IAppHost _host;

    public WpfXamlSource(IAppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public async Task<string> ReadAsync(string elementId, CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync(async () =>
        {
            var mainWindow = _host.GetMainWindow() as DependencyObject;
            if (mainWindow == null) return "";

            var element = FindElementById(mainWindow, elementId);
            if (element == null) return "";

            try
            {
                return XamlWriter.Save(element);
            }
            catch
            {
                return "";
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> ReadDocumentAsync(string documentUri, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            try
            {
                string path = ResolvePath(documentUri);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }
            catch { }

            return "";
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task WriteDocumentAsync(string documentUri, string xaml, CancellationToken cancellationToken = default)
    {
        await Task.Run(() =>
        {
            try
            {
                string path = ResolvePath(documentUri);
                var dir = Path.GetDirectoryName(path);
                if (dir != null && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, xaml);
            }
            catch { }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> ListDocumentsAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var docs = new List<string>();

            // Scan assembly resources
            var assembly = System.Reflection.Assembly.GetEntryAssembly();
            if (assembly != null)
            {
                foreach (var resource in assembly.GetManifestResourceNames())
                {
                    if (resource.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                    {
                        docs.Add(resource);
                    }
                }
            }

            // Scan source directory
            var baseDir = AppContext.BaseDirectory;
            try
            {
                foreach (var file in Directory.EnumerateFiles(baseDir, "*.xaml", SearchOption.AllDirectories))
                {
                    docs.Add(file);
                }
            }
            catch { }

            return docs;
        }, cancellationToken).ConfigureAwait(false);
    }

    private string ResolvePath(string documentUri)
    {
        if (documentUri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return documentUri.Substring("file://".Length);
        }

        if (Path.IsPathRooted(documentUri))
        {
            return documentUri;
        }

        return Path.Combine(AppContext.BaseDirectory, documentUri);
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
