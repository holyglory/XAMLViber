using System;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Wpf;

public sealed class WpfHotReloadAdapter : IHotReloadClient
{
    private readonly IAppHost _host;

    public WpfHotReloadAdapter(IAppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public event EventHandler<HotReloadAppliedEventArgs>? Applied;

    public async Task ApplyXamlAsync(string documentUri, string xaml, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            try
            {
                var element = XamlReader.Parse(xaml);
                if (element is FrameworkElement fe)
                {
                    var mainWindow = _host.GetMainWindow() as Window;
                    if (mainWindow != null)
                    {
                        // Simple replacement: if the parsed element matches the window type, update content
                        if (element is Window window)
                        {
                            mainWindow.Content = window.Content;
                        }
                        else
                        {
                            mainWindow.Content = element;
                        }
                    }
                }

                OnApplied(new[] { documentUri });
            }
            catch { }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task ApplyMetadataUpdateAsync(byte[] metadataDelta, byte[] ilDelta, byte[] pdbDelta, CancellationToken cancellationToken = default)
    {
        await Task.Run(() =>
        {
            try
            {
                // Use System.Reflection.Metadata.MetadataUpdater if available
                var type = Type.GetType("System.Reflection.Metadata.MetadataUpdater, System.Reflection.Metadata");
                if (type != null)
                {
                    var method = type.GetMethod("ApplyUpdate", BindingFlags.Public | BindingFlags.Static);
                    if (method != null)
                    {
                        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                        foreach (var asm in assemblies)
                        {
                            try
                            {
                                method.Invoke(null, new object[] { asm, metadataDelta, ilDelta, pdbDelta });
                            }
                            catch { }
                        }
                    }
                }

                // Invoke any handlers marked with MetadataUpdateHandlerAttribute
                var assemblies2 = AppDomain.CurrentDomain.GetAssemblies();
                foreach (var asm in assemblies2)
                {
                    try
                    {
                        var types = asm.GetTypes();
                        foreach (var t in types)
                        {
                            var attrType = Type.GetType("System.Reflection.Metadata.MetadataUpdateHandlerAttribute");
                            if (attrType != null)
                            {
                                var attr = t.GetCustomAttribute(attrType);
                                if (attr != null)
                                {
                                    var method = t.GetMethod("UpdateHandler", BindingFlags.Public | BindingFlags.Static);
                                    if (method != null)
                                    {
                                        method.Invoke(null, new object[] { typeof(object) });
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }

                OnApplied(Array.Empty<string>());
            }
            catch { }
        }, cancellationToken).ConfigureAwait(false);
    }

    private void OnApplied(IReadOnlyList<string> changedFiles)
    {
        Applied?.Invoke(this, new HotReloadAppliedEventArgs
        {
            ChangedFiles = changedFiles,
            Timestamp = DateTimeOffset.UtcNow
        });
    }
}
