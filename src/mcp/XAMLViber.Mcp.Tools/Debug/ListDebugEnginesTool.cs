using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class ListDebugEnginesTool : IMcpTool
{
    private readonly DebugEngineRegistry _registry;

    public ListDebugEnginesTool(DebugEngineRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public static ToolDefinition Definition => new(
        Name: "list_debug_engines",
        Description: "List available debug engines (netcoredbg, vsdbg) and their capabilities.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>()));

    public Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var engines = new List<object>();

            // Check netcoredbg availability
            var netCoreDbgAvailable = CheckNetCoreDbgAvailable();
            engines.Add(new
            {
                name = "netcoredbg",
                available = netCoreDbgAvailable,
                capabilities = new
                {
                    supportsConditionalBreakpoints = true,
                    supportsFunctionBreakpoints = true,
                    supportsEditAndContinue = false,
                    supportsAsyncStacks = true,
                    supportsDataBreakpoints = false
                }
            });

            // vsdbg is available only if explicitly configured
            engines.Add(new
            {
                name = "vsdbg",
                available = false, // Not configured unless explicitly provided
                capabilities = new
                {
                    supportsConditionalBreakpoints = true,
                    supportsFunctionBreakpoints = true,
                    supportsEditAndContinue = true,
                    supportsAsyncStacks = true,
                    supportsDataBreakpoints = true
                }
            });

            return Task.FromResult(new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(engines) }));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to list debug engines: {ex.Message}") }));
        }
    }

    private static bool CheckNetCoreDbgAvailable()
    {
        // Check if netcoredbg is in PATH or NETCOREDBG_PATH env var
        var envPath = Environment.GetEnvironmentVariable("NETCOREDBG_PATH");
        if (!string.IsNullOrEmpty(envPath) && File.Exists(envPath))
            return true;

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            var candidate = Path.Combine(dir, "netcoredbg");
            if (File.Exists(candidate))
                return true;
        }

        return false;
    }
}
