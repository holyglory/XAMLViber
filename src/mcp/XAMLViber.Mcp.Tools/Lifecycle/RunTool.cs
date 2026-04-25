using XAMLViber.Daemon;
using XAMLViber.Daemon.BuildHost;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Lifecycle;

public sealed class RunTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "project_path" };
    private readonly BuildRunner _buildRunner;
    private readonly DaemonSolutionState _solutionState;
    private readonly RunningProcessRegistry _processRegistry;

    public RunTool(BuildRunner buildRunner, DaemonSolutionState solutionState, RunningProcessRegistry processRegistry)
    {
        _buildRunner = buildRunner ?? throw new ArgumentNullException(nameof(buildRunner));
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
        _processRegistry = processRegistry ?? throw new ArgumentNullException(nameof(processRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "run",
        Description: "Run a project. Returns a key to track the running process.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["project_path"] = new ToolSchema("string", Description: "Project path to run."),
                ["configuration"] = new ToolSchema("string", Description: "Build configuration (default: 'Debug')."),
                ["target_framework"] = new ToolSchema("string", Description: "Target framework (default: first TFM in project)."),
                ["device_id"] = new ToolSchema("string", Description: "Device ID (default: local desktop).")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var projectPath = ToolArgs.GetRequiredString(call.Arguments, "project_path");
            var configuration = ToolArgs.GetOptionalString(call.Arguments, "configuration") ?? "Debug";
            var deviceId = ToolArgs.GetOptionalString(call.Arguments, "device_id") ?? "local";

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

            var buildRequest = new BuildRequest(
                ProjectPath: projectPath,
                Configuration: configuration,
                TargetFramework: targetFramework,
                RuntimeIdentifier: null,
                Properties: null);

            var handle = await _buildRunner.RunAsync(buildRequest, cancellationToken).ConfigureAwait(false);

            var key = Guid.NewGuid().ToString();
            _processRegistry.Register(key, handle);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(new { key, pid = handle.ProcessId }) });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to run project: {ex.Message}") });
        }
    }
}
