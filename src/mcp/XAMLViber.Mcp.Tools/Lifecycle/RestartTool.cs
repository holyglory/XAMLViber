using XAMLViber.Daemon;
using XAMLViber.Daemon.BuildHost;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Lifecycle;

public sealed class RestartTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "key", "project_path" };
    private readonly BuildRunner _buildRunner;
    private readonly RunningProcessRegistry _processRegistry;
    private readonly DaemonSolutionState _solutionState;

    public RestartTool(BuildRunner buildRunner, RunningProcessRegistry processRegistry, DaemonSolutionState solutionState)
    {
        _buildRunner = buildRunner ?? throw new ArgumentNullException(nameof(buildRunner));
        _processRegistry = processRegistry ?? throw new ArgumentNullException(nameof(processRegistry));
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "restart",
        Description: "Stop a running process and start it again with the same project settings.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["key"] = new ToolSchema("string", Description: "Process key to restart."),
                ["project_path"] = new ToolSchema("string", Description: "Project path to run."),
                ["configuration"] = new ToolSchema("string", Description: "Build configuration (default: 'Debug')."),
                ["target_framework"] = new ToolSchema("string", Description: "Target framework (default: first TFM).")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var key = ToolArgs.GetRequiredString(call.Arguments, "key");
            var projectPath = ToolArgs.GetRequiredString(call.Arguments, "project_path");
            var configuration = ToolArgs.GetOptionalString(call.Arguments, "configuration") ?? "Debug";

            // Stop existing
            if (_processRegistry.TryRemove(key, out var handle) && handle != null)
            {
                await handle.KillAsync().ConfigureAwait(false);
                await handle.DisposeAsync().ConfigureAwait(false);
            }

            // Validate project exists
            if (_solutionState.Graph == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("No solution opened. Call open_solution first.") });
            }

            var project = _solutionState.Graph.Projects.FirstOrDefault(p => p.Path == projectPath);
            if (project == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Project not found: {projectPath}") });
            }

            var targetFramework = ToolArgs.GetOptionalString(call.Arguments, "target_framework");
            if (string.IsNullOrEmpty(targetFramework))
            {
                targetFramework = project.TargetFrameworks.Count > 0 ? project.TargetFrameworks[0] : "net10.0";
            }

            // Run again with same key
            var buildRequest = new BuildRequest(
                ProjectPath: projectPath,
                Configuration: configuration,
                TargetFramework: targetFramework,
                RuntimeIdentifier: null,
                Properties: null);

            var newHandle = await _buildRunner.RunAsync(buildRequest, cancellationToken).ConfigureAwait(false);
            _processRegistry.Register(key, newHandle);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(new { key, pid = newHandle.ProcessId }) });
        }
        catch (ArgumentException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Invalid argument: {ex.Message}") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to restart process: {ex.Message}") });
        }
    }
}
