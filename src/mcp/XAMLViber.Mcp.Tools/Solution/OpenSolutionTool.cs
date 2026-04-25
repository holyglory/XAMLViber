using XAMLViber.Daemon.BuildHost;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Solution;

public sealed class OpenSolutionTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "path" };
    private readonly SolutionLoader _solutionLoader;
    private readonly Daemon.DaemonSolutionState _solutionState;

    public OpenSolutionTool(SolutionLoader solutionLoader, Daemon.DaemonSolutionState solutionState)
    {
        _solutionLoader = solutionLoader ?? throw new ArgumentNullException(nameof(solutionLoader));
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "open_solution",
        Description: "Open a solution file and load its project graph. Stores the graph for use by other solution tools.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["path"] = new ToolSchema("string", Description: "Full path to the .sln or .slnx file.")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var path = ToolArgs.GetRequiredString(call.Arguments, "path");

            if (!File.Exists(path))
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Solution file not found: {path}") });
            }

            var graph = await _solutionLoader.LoadAsync(path, cancellationToken).ConfigureAwait(false);

            _solutionState.SolutionPath = path;
            _solutionState.Graph = graph;

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new TextToolContent($"Opened: {path} ({graph.Projects.Count} projects)") });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to open solution: {ex.Message}") });
        }
    }
}
