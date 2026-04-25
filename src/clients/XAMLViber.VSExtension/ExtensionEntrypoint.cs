using Microsoft.VisualStudio.Extensibility;
using Microsoft.VisualStudio.ProjectSystem;
using XAMLViber.Protocol;
using XAMLViber.Runtime;
using XAMLViber.Transport;

namespace XAMLViber.VSExtension;

/// <summary>
/// Entry point recognized by the VisualStudio.Extensibility SDK host.
/// Initializes the XAMLViber extension, discovers the daemon facade, and registers commands and tool windows.
/// </summary>
public sealed class ExtensionEntrypoint : Extension
{
    public override ExtensionConfiguration ExtensionConfiguration =>
        new()
        {
            Metadata = new(
                id: "XAMLViberVSExtension.0987f4ac-c47c-4f24-b90c-5c12a49ecb8f",
                version: new(0, 1, 0),
                publisherName: "xamlviber",
                displayName: "XAMLViber",
                description: "XAMLViber integration for Visual Studio 2026"
            )
        };

    public override async Task InitializeAsync(ExtensionContext context, CancellationToken cancellationToken)
    {
        // Discover the daemon facade token from the filesystem
        var (endpoint, token) = DiscoverFacadeToken();

        if (endpoint != null && token != null)
        {
            // Initialize daemon connection
            var daemonConnection = new DaemonConnection(endpoint, token);
            await daemonConnection.ConnectAsync(cancellationToken);

            // Register the visual tree tool window
            var toolWindow = context.AddToolWindow(
                id: "xamlviber.visualTree",
                displayName: "XAMLViber Visual Tree",
                windowType: typeof(VisualTreeToolWindow)
            );

            // Register commands
            RegisterCommands(context, daemonConnection);
        }
    }

    private static (Uri? Endpoint, string? Token) DiscoverFacadeToken()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var xamlviberDir = Path.Combine(appDataPath, "XAMLViber");

        if (!Directory.Exists(xamlviberDir))
        {
            return (null, null);
        }

        var tokenFiles = Directory.GetFiles(xamlviberDir, "session-*.json");
        if (tokenFiles.Length == 0)
        {
            return (null, null);
        }

        try
        {
            var tokenFile = tokenFiles.First();
            var (endpoint, token) = TokenFile.Read(tokenFile);
            return (endpoint, token);
        }
        catch
        {
            return (null, null);
        }
    }

    private static void RegisterCommands(ExtensionContext context, DaemonConnection daemonConnection)
    {
        // Register connect command
        var connectCommand = context.AddCommand(
            id: "xamlviber.connect",
            displayName: "Connect to XAMLViber Daemon",
            tooltip: "Connect to a running XAMLViber daemon instance"
        );

        connectCommand.Executed += async (obj) =>
        {
            // Placeholder: prompts user for endpoint/token and reconnects
            // Real implementation would show VS input dialogs
        };

        // Register show visual tree command
        var showTreeCommand = context.AddCommand(
            id: "xamlviber.showVisualTree",
            displayName: "Show Visual Tree",
            tooltip: "Open the XAMLViber visual tree inspector"
        );

        showTreeCommand.Executed += async (obj) =>
        {
            // Show the tool window
        };
    }
}
