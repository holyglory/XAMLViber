using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Mcp.Tools.Debug;
using XAMLViber.Mcp.Tools.Diagnostics;
using XAMLViber.Mcp.Tools.Lifecycle;
using XAMLViber.Mcp.Tools.Solution;
using XAMLViber.Mcp.Tools.Xaml;
using XAMLViber.Runtime;

namespace XAMLViber.Mcp.Tools;

/// <summary>
/// Provides the daemon-local tools (Solution + Lifecycle + Xaml).
/// These are registered only on the daemon side, not in the runtime.
/// Consumed by the MCP Facade to populate the daemon's local ToolRegistry.
/// </summary>
public sealed class DaemonToolProvider : IToolProvider
{
    public void RegisterTools(ToolRegistry registry, IServiceProvider services)
    {
        // Solution tools
        var openSolutionTool = services.GetRequiredService<OpenSolutionTool>();
        registry.Register(OpenSolutionTool.Definition, openSolutionTool.ExecuteAsync);

        var listProjectsTool = services.GetRequiredService<ListProjectsTool>();
        registry.Register(ListProjectsTool.Definition, listProjectsTool.ExecuteAsync);

        var getProjectGraphTool = services.GetRequiredService<GetProjectGraphTool>();
        registry.Register(GetProjectGraphTool.Definition, getProjectGraphTool.ExecuteAsync);

        var getDiagnosticsTool = services.GetRequiredService<GetDiagnosticsTool>();
        registry.Register(GetDiagnosticsTool.Definition, getDiagnosticsTool.ExecuteAsync);

        // Lifecycle tools
        var runTool = services.GetRequiredService<RunTool>();
        registry.Register(RunTool.Definition, runTool.ExecuteAsync);

        var stopTool = services.GetRequiredService<StopTool>();
        registry.Register(StopTool.Definition, stopTool.ExecuteAsync);

        var attachTool = services.GetRequiredService<AttachTool>();
        registry.Register(AttachTool.Definition, attachTool.ExecuteAsync);

        var restartTool = services.GetRequiredService<RestartTool>();
        registry.Register(RestartTool.Definition, restartTool.ExecuteAsync);

        var deployToDeviceTool = services.GetRequiredService<DeployToDeviceTool>();
        registry.Register(DeployToDeviceTool.Definition, deployToDeviceTool.ExecuteAsync);

        var listDevicesTool = services.GetRequiredService<ListDevicesTool>();
        registry.Register(ListDevicesTool.Definition, listDevicesTool.ExecuteAsync);

        // XAML tools
        var readFileTool = services.GetRequiredService<ReadFileTool>();
        registry.Register(ReadFileTool.Definition, readFileTool.ExecuteAsync);

        var writeFileTool = services.GetRequiredService<WriteFileTool>();
        registry.Register(WriteFileTool.Definition, writeFileTool.ExecuteAsync);

        var applyEditTool = services.GetRequiredService<ApplyEditTool>();
        registry.Register(ApplyEditTool.Definition, applyEditTool.ExecuteAsync);

        var hotReloadStatusTool = services.GetRequiredService<HotReloadStatusTool>();
        registry.Register(HotReloadStatusTool.Definition, hotReloadStatusTool.ExecuteAsync);

        // Debug tools
        var listDebugEnginesTool = services.GetRequiredService<ListDebugEnginesTool>();
        registry.Register(ListDebugEnginesTool.Definition, listDebugEnginesTool.ExecuteAsync);

        var setBreakpointTool = services.GetRequiredService<SetBreakpointTool>();
        registry.Register(SetBreakpointTool.Definition, setBreakpointTool.ExecuteAsync);

        var continueTool = services.GetRequiredService<ContinueTool>();
        registry.Register(ContinueTool.Definition, continueTool.ExecuteAsync);

        var stepTool = services.GetRequiredService<StepTool>();
        registry.Register(StepTool.Definition, stepTool.ExecuteAsync);

        var evaluateTool = services.GetRequiredService<EvaluateTool>();
        registry.Register(EvaluateTool.Definition, evaluateTool.ExecuteAsync);

        var getStackTool = services.GetRequiredService<GetStackTool>();
        registry.Register(GetStackTool.Definition, getStackTool.ExecuteAsync);

        var getLocalsTool = services.GetRequiredService<GetLocalsTool>();
        registry.Register(GetLocalsTool.Definition, getLocalsTool.ExecuteAsync);

        // Diagnostics tools
        var tailLogsTool = services.GetRequiredService<TailLogsTool>();
        registry.Register(TailLogsTool.Definition, tailLogsTool.ExecuteAsync);

        var getBindingErrorsTool = services.GetRequiredService<GetBindingErrorsTool>();
        registry.Register(GetBindingErrorsTool.Definition, getBindingErrorsTool.ExecuteAsync);

        var getExceptionsTool = services.GetRequiredService<GetExceptionsTool>();
        registry.Register(GetExceptionsTool.Definition, getExceptionsTool.ExecuteAsync);

        var heapDumpTool = services.GetRequiredService<HeapDumpTool>();
        registry.Register(HeapDumpTool.Definition, heapDumpTool.ExecuteAsync);

        var cpuTraceTool = services.GetRequiredService<CpuTraceTool>();
        registry.Register(CpuTraceTool.Definition, cpuTraceTool.ExecuteAsync);
    }
}
