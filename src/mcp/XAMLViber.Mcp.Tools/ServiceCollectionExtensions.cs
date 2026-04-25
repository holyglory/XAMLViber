using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Mcp.Tools.Debug;
using XAMLViber.Mcp.Tools.Diagnostics;
using XAMLViber.Mcp.Tools.Inspection;
using XAMLViber.Mcp.Tools.Interaction;
using XAMLViber.Mcp.Tools.Lifecycle;
using XAMLViber.Mcp.Tools.Solution;
using XAMLViber.Mcp.Tools.Xaml;

namespace XAMLViber.Mcp.Tools;

/// <summary>
/// Extension methods to register MCP tools into the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Register only the runtime-side tools (session-scoped: inspection + interaction).
    /// These tools consume IVisualTreeInspector, IInputSimulator, IScreenshotProvider.
    /// </summary>
    public static IServiceCollection AddXAMLViberRuntimeTools(this IServiceCollection services)
    {
        // Inspection tools
        services.AddTransient<ScreenshotTool>();
        services.AddTransient<GetElementTool>();
        services.AddTransient<GetVisualTreeTool>();

        // Interaction tools
        services.AddTransient<ClickTool>();
        services.AddTransient<TypeTool>();

        return services;
    }

    /// <summary>
    /// Register the daemon-side tools (Solution + Lifecycle + Xaml + Debug + Diagnostics).
    /// Also includes the 5 runtime-side tools for forwarding from the daemon facade.
    /// </summary>
    public static IServiceCollection AddXAMLViberDaemonTools(this IServiceCollection services)
    {
        // Runtime-side tools (for forwarding)
        services.AddTransient<ScreenshotTool>();
        services.AddTransient<GetElementTool>();
        services.AddTransient<GetVisualTreeTool>();
        services.AddTransient<ClickTool>();
        services.AddTransient<TypeTool>();

        // Solution tools (daemon-local)
        services.AddTransient<OpenSolutionTool>();
        services.AddTransient<ListProjectsTool>();
        services.AddTransient<GetProjectGraphTool>();
        services.AddTransient<GetDiagnosticsTool>();

        // Lifecycle tools (daemon-local)
        services.AddTransient<RunTool>();
        services.AddTransient<StopTool>();
        services.AddTransient<AttachTool>();
        services.AddTransient<RestartTool>();
        services.AddTransient<DeployToDeviceTool>();
        services.AddTransient<ListDevicesTool>();

        // XAML tools (daemon-local)
        services.AddTransient<ReadFileTool>();
        services.AddTransient<WriteFileTool>();
        services.AddTransient<ApplyEditTool>();
        services.AddTransient<HotReloadStatusTool>();

        // Debug tools (daemon-local)
        services.AddTransient<ListDebugEnginesTool>();
        services.AddTransient<SetBreakpointTool>();
        services.AddTransient<ContinueTool>();
        services.AddTransient<StepTool>();
        services.AddTransient<EvaluateTool>();
        services.AddTransient<GetStackTool>();
        services.AddTransient<GetLocalsTool>();

        // Diagnostics tools (daemon-local)
        services.AddTransient<TailLogsTool>();
        services.AddTransient<GetBindingErrorsTool>();
        services.AddTransient<GetExceptionsTool>();
        services.AddTransient<HeapDumpTool>();
        services.AddTransient<CpuTraceTool>();

        return services;
    }

    /// <summary>
    /// Backward compatibility: delegates to AddXAMLViberDaemonTools.
    /// </summary>
    [Obsolete("Use AddXAMLViberRuntimeTools or AddXAMLViberDaemonTools instead.", false)]
    public static IServiceCollection AddXAMLViberMcpTools(this IServiceCollection services)
    {
        return services.AddXAMLViberDaemonTools();
    }
}
