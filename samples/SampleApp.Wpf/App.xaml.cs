using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Mcp.Tools;
using XAMLViber.Runtime;
using XAMLViber.Runtime.Wpf;

namespace SampleApp.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Build the service collection
        var services = new ServiceCollection();

        // Add XAMLViber services
        services.AddXAMLViberDebugServer();
        services.AddXAMLViberWpf();
        services.AddXAMLViberRuntimeTools();

        var provider = services.BuildServiceProvider();

        // Resolve and start the runtime
        var runtime = provider.GetRequiredService<XamlViberRuntime>();
        try
        {
            runtime.StartAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "XAMLViber failed to start");
            Shutdown(1);
            return;
        }

        // Show the main window
        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
