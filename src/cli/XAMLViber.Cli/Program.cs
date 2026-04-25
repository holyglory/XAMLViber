using System.Text.Json;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Cli;

public static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static async Task<int> Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] == "--help" || args[0] == "-h" || args[0] == "help")
            {
                await PrintHelp();
                return 0;
            }

            var command = args[0];
            var commandArgs = args.Skip(1).ToArray();

            return await ExecuteCommand(command, commandArgs);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteCommand(string command, string[] commandArgs)
    {
        // M1 commands: direct MCP connection (M1 agent loop)
        if (command == "screenshot")
            return await ExecuteScreenshot(commandArgs);
        if (command == "click")
            return await ExecuteClick(commandArgs);
        if (command == "type")
            return await ExecuteType(commandArgs);
        if (command == "tree")
            return await ExecuteTree(commandArgs);
        if (command == "element")
            return await ExecuteElement(commandArgs);

        // M2 commands: daemon facade connection
        if (command == "open")
            return await ExecuteOpen(commandArgs);
        if (command == "run")
            return await ExecuteRun(commandArgs);
        if (command == "stop")
            return await ExecuteStop(commandArgs);
        if (command == "restart")
            return await ExecuteRestart(commandArgs);
        if (command == "attach")
            return await ExecuteAttach(commandArgs);
        if (command == "devices")
            return await ExecuteDevices(commandArgs);
        if (command == "projects")
            return await ExecuteProjects(commandArgs);
        if (command == "graph")
            return await ExecuteGraph(commandArgs);
        if (command == "diagnostics")
            return await ExecuteDiagnostics(commandArgs);

        // M2 subcommands: daemon management
        if (command == "daemon")
            return await ExecuteDaemon(commandArgs);

        // Future commands
        if (command == "logs")
        {
            await Console.Error.WriteLineAsync("logs: lands in M9 scope");
            return 1;
        }
        if (command == "xaml")
        {
            await Console.Error.WriteLineAsync("xaml: lands in M3 scope");
            return 1;
        }

        await PrintUnknownCommand(command);
        return 1;
    }

    // M1 Commands (direct connection)

    private static async Task<int> ExecuteScreenshot(string[] args)
    {
        var outFile = TryGetOption(args, "--out");
        var element = TryGetOption(args, "--element");
        var format = TryGetOption(args, "--format") ?? "png";

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveRuntime();
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?> { ["format"] = format };
            if (!string.IsNullOrEmpty(element))
                toolArgs["element_id"] = element;

            var result = await client.CallToolAsync(new ToolCall("screenshot", toolArgs), default);
            return await WriteResult(result, outFile);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteClick(string[] args)
    {
        var element = args.FirstOrDefault();
        if (string.IsNullOrEmpty(element))
        {
            await Console.Error.WriteLineAsync("Usage: click <element-id> [--button left|right] [--double]");
            return 1;
        }
        var button = TryGetOption(args, "--button") ?? "left";
        var isDouble = args.Contains("--double");

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveRuntime();
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?>
            {
                ["element_id"] = element,
                ["button"] = button,
                ["double"] = isDouble
            };

            var result = await client.CallToolAsync(new ToolCall("click", toolArgs), default);
            return await WriteResult(result);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteType(string[] args)
    {
        if (args.Length < 2)
        {
            await Console.Error.WriteLineAsync("Usage: type <element-id> <text> [--clear-first]");
            return 1;
        }
        var element = args[0];
        var text = args[1];
        var clearFirst = args.Contains("--clear-first");

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveRuntime();
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?>
            {
                ["element_id"] = element,
                ["text"] = text,
                ["clear_first"] = clearFirst
            };

            var result = await client.CallToolAsync(new ToolCall("type", toolArgs), default);
            return await WriteResult(result);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteTree(string[] args)
    {
        var root = TryGetOption(args, "--root");
        var depthStr = TryGetOption(args, "--depth");
        _ = int.TryParse(depthStr, out var depth);

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveRuntime();
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?>();
            if (!string.IsNullOrEmpty(root))
                toolArgs["root_id"] = root;
            if (depth > 0)
                toolArgs["max_depth"] = depth;

            var result = await client.CallToolAsync(new ToolCall("get_visual_tree", toolArgs), default);
            return await WriteResult(result);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteElement(string[] args)
    {
        var element = args.FirstOrDefault();
        if (string.IsNullOrEmpty(element))
        {
            await Console.Error.WriteLineAsync("Usage: element <element-id>");
            return 1;
        }

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveRuntime();
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?> { ["element_id"] = element };
            var result = await client.CallToolAsync(new ToolCall("get_element", toolArgs), default);
            return await WriteResult(result);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    // M2 Commands (daemon facade connection)

    private static async Task<int> ExecuteOpen(string[] args)
    {
        var path = args.FirstOrDefault();
        if (string.IsNullOrEmpty(path))
        {
            await Console.Error.WriteLineAsync("Usage: open <path>");
            return 1;
        }

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?> { ["path"] = path };
            var result = await client.CallToolAsync(new ToolCall("open_solution", toolArgs), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteRun(string[] args)
    {
        var project = TryGetOption(args, "--project");
        var config = TryGetOption(args, "--configuration") ?? "Debug";
        var framework = TryGetOption(args, "--framework");
        var device = TryGetOption(args, "--device");

        if (string.IsNullOrEmpty(project))
        {
            await Console.Error.WriteLineAsync("Usage: run --project <path> [--configuration <config>] [--framework <framework>] [--device <id>]");
            return 1;
        }

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?>
            {
                ["project_path"] = project,
                ["configuration"] = config
            };
            if (!string.IsNullOrEmpty(framework))
                toolArgs["framework"] = framework;
            if (!string.IsNullOrEmpty(device))
                toolArgs["device_id"] = device;

            var result = await client.CallToolAsync(new ToolCall("run", toolArgs), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteStop(string[] args)
    {
        var key = args.FirstOrDefault();
        if (string.IsNullOrEmpty(key))
        {
            await Console.Error.WriteLineAsync("Usage: stop <key>");
            return 1;
        }

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?> { ["key"] = key };
            var result = await client.CallToolAsync(new ToolCall("stop", toolArgs), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteRestart(string[] args)
    {
        var key = args.FirstOrDefault();
        if (string.IsNullOrEmpty(key))
        {
            await Console.Error.WriteLineAsync("Usage: restart <key>");
            return 1;
        }

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?> { ["key"] = key };
            var result = await client.CallToolAsync(new ToolCall("restart", toolArgs), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteAttach(string[] args)
    {
        // attach [--endpoint <u> --token <t>] | [--pid <n>]
        var endpoint = TryGetOption(args, "--endpoint");
        var token = TryGetOption(args, "--token");
        var pidStr = TryGetOption(args, "--pid");

        if (string.IsNullOrEmpty(pidStr) && (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(token)))
        {
            await Console.Error.WriteLineAsync("Usage: attach [--endpoint <uri> --token <token>] | [--pid <n>]");
            return 1;
        }

        try
        {
            var (daemonEndpoint, daemonToken) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(daemonEndpoint, daemonToken);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?>();
            if (!string.IsNullOrEmpty(pidStr))
                toolArgs["pid"] = pidStr;
            if (!string.IsNullOrEmpty(endpoint))
                toolArgs["endpoint"] = endpoint;
            if (!string.IsNullOrEmpty(token))
                toolArgs["token"] = token;

            var result = await client.CallToolAsync(new ToolCall("attach", toolArgs), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteDevices(string[] args)
    {
        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var result = await client.CallToolAsync(new ToolCall("list_devices", new Dictionary<string, object?>()), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteProjects(string[] args)
    {
        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var result = await client.CallToolAsync(new ToolCall("list_projects", new Dictionary<string, object?>()), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteGraph(string[] args)
    {
        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var result = await client.CallToolAsync(new ToolCall("get_project_graph", new Dictionary<string, object?>()), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> ExecuteDiagnostics(string[] args)
    {
        var project = TryGetOption(args, "--project");

        try
        {
            var (endpoint, token) = ConnectionResolver.ResolveDaemon(null);
            await using var daemon = new DaemonClient();
            await daemon.ConnectAsync(endpoint, token);
            await using var client = await daemon.OpenMcpAsync();

            var toolArgs = new Dictionary<string, object?>();
            if (!string.IsNullOrEmpty(project))
                toolArgs["project_path"] = project;

            var result = await client.CallToolAsync(new ToolCall("get_diagnostics", toolArgs), default);
            return await WriteResult(result);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    // M2 Daemon subcommands (no MCP connection)

    private static async Task<int> ExecuteDaemon(string[] args)
    {
        if (args.Length == 0)
        {
            await Console.Error.WriteLineAsync("Usage: daemon <start|stop|status> [options]");
            return 1;
        }

        var subcommand = args[0];
        var subArgs = args.Skip(1).ToArray();

        if (subcommand == "start")
            return await ExecuteDaemonStart(subArgs);
        if (subcommand == "stop")
            return await ExecuteDaemonStop(subArgs);
        if (subcommand == "status")
            return await ExecuteDaemonStatus(subArgs);

        await Console.Error.WriteLineAsync($"Unknown daemon subcommand: {subcommand}");
        return 1;
    }

    private static async Task<int> ExecuteDaemonStart(string[] args)
    {
        var portStr = TryGetOption(args, "--port");
        var tokenFile = TryGetOption(args, "--token-file");

        int? port = null;
        if (!string.IsNullOrEmpty(portStr) && int.TryParse(portStr, out var p))
            port = (int?)p;

        return await DaemonManager.StartAsync(port, tokenFile);
    }

    private static async Task<int> ExecuteDaemonStop(string[] args)
    {
        return await DaemonManager.StopAsync();
    }

    private static async Task<int> ExecuteDaemonStatus(string[] args)
    {
        return await DaemonManager.StatusAsync();
    }

    // Helpers

    private static string? TryGetOption(string[] args, string optionName)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == optionName)
                return args[i + 1];
        }
        return null;
    }

    private static async Task PrintHelp()
    {
        await Console.Out.WriteLineAsync(@"xvib — the XAMLViber command-line driver.

Global Options:
  --endpoint <uri>        MCP server endpoint URI
  --token <token>         Authentication token
  --token-file <path>     Path to token file
  --daemon-endpoint <uri> Daemon facade endpoint

Commands (M1 - Direct interaction):
  screenshot              Capture a screenshot
  click                   Click an element
  type                    Type text into an element
  tree                    Get the visual tree
  element                 Get element details

Commands (M2 - Daemon orchestration):
  open <path>             Open a solution file
  run --project <path>    Run a project
  stop <key>              Stop a process
  restart <key>           Restart a process
  attach                  Attach to a process
  devices                 List available devices
  projects                List projects
  graph                   Get project graph
  diagnostics             Get diagnostics
  daemon                  Manage daemon process

Daemon subcommands:
  daemon start [--port <n>]    Start daemon
  daemon stop                  Stop daemon
  daemon status                Check daemon status

Commands (M3+ - Future):
  logs                    Tail logs (M9 scope)
  xaml                    XAML operations (M3 scope)

Examples:
  xvib screenshot --out=screen.png
  xvib click button-id
  xvib type input-id ""hello world""
  xvib tree --root root-element
  xvib element element-id
  xvib open /path/to/solution.sln
  xvib run --project /path/to/project.csproj
  xvib daemon start --port 5000
  xvib daemon status
");
    }

    private static async Task PrintUnknownCommand(string command)
    {
        await Console.Error.WriteLineAsync($"Unknown command: {command}");
        await Console.Error.WriteLineAsync("Use 'xvib --help' to see available commands.");
    }

    private static async Task<int> WriteResult(ToolResult result, string? outputFilePath = null)
    {
        if (result.IsError)
        {
            foreach (var content in result.Content.OfType<TextToolContent>())
                await Console.Error.WriteLineAsync(content.Text);
            return 1;
        }

        foreach (var content in result.Content)
        {
            switch (content)
            {
                case TextToolContent t:
                    Console.WriteLine(t.Text);
                    break;
                case JsonToolContent j:
                    Console.WriteLine(JsonSerializer.Serialize(j.Value, JsonOptions));
                    break;
                case ImageToolContent i:
                    var bytes = Convert.FromBase64String(i.Base64Data);
                    if (!string.IsNullOrEmpty(outputFilePath))
                    {
                        await File.WriteAllBytesAsync(outputFilePath, bytes);
                        Console.WriteLine($"Saved {bytes.Length} bytes to {outputFilePath}");
                    }
                    else
                    {
                        using var stdout = Console.OpenStandardOutput();
                        await stdout.WriteAsync(bytes);
                    }
                    break;
            }
        }
        return 0;
    }
}
