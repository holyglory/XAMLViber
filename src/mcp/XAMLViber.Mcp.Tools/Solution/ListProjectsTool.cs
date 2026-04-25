using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Solution;

public sealed class ListProjectsTool : IMcpTool
{
    private readonly Daemon.DaemonSolutionState _solutionState;

    public ListProjectsTool(Daemon.DaemonSolutionState solutionState)
    {
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "list_projects",
        Description: "List all projects in the currently opened solution.",
        InputSchema: new ToolSchema(Type: "object"));

    public Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            if (_solutionState.Graph == null)
            {
                return Task.FromResult(new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("No solution opened. Call open_solution first.") }));
            }

            var projects = _solutionState.Graph.Projects.Select(p => new
            {
                p.Path,
                p.Name,
                TargetFrameworks = p.TargetFrameworks,
                p.OutputType,
                p.IsExecutable
            }).ToList();

            return Task.FromResult(new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(projects) }));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to list projects: {ex.Message}") }));
        }
    }
}
