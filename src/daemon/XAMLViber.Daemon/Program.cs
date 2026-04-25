#pragma warning disable IDE0005
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using XAMLViber.Abstractions;
using XAMLViber.Daemon;
using XAMLViber.Devices.Desktop;
using XAMLViber.Runtime;
#pragma warning restore IDE0005

namespace XAMLViber.Daemon;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                var options = new DaemonOptions();

                // Parse command line arguments
                for (var i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--port" && i + 1 < args.Length)
                    {
                        if (int.TryParse(args[i + 1], out var port))
                        {
                            options.BindEndpoint = new Uri($"ws://127.0.0.1:{port}");
                            i++;
                        }
                    }
                    else if (args[i] == "--token-file" && i + 1 < args.Length)
                    {
                        options.TokenFilePath = args[i + 1];
                        i++;
                    }
                }

                // Set default token file path
                if (string.IsNullOrEmpty(options.TokenFilePath))
                {
                    var defaultDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "XAMLViber"
                    );
                    Directory.CreateDirectory(defaultDir);
                    options.TokenFilePath = Path.Combine(defaultDir, $"daemon-{Guid.NewGuid():N}.json");
                }

                services.Configure<DaemonOptions>(opts =>
                {
                    opts.BindEndpoint = options.BindEndpoint;
                    opts.TokenFilePath = options.TokenFilePath;
                });

                services.AddXAMLViberDesktopDevices();

                services.AddSingleton<SessionManager>();
                services.AddSingleton<ToolRegistry>();
                services.AddSingleton<DeviceRegistry>(sp =>
                {
                    var bridges = sp.GetServices<IDeviceBridge>();
                    return new DeviceRegistry(bridges);
                });
                services.AddHostedService(sp =>
                    new DaemonHost(options, sp.GetRequiredService<SessionManager>(), sp.GetRequiredService<ToolRegistry>(), sp)
                );
            })
            .Build();

        try
        {
            await host.RunAsync().ConfigureAwait(false);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fatal error: {ex.Message}");
            return 1;
        }
    }
}
