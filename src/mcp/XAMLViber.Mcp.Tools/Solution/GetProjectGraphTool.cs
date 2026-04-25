using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Solution;

public sealed class GetProjectGraphTool : IMcpTool
{
    private readonly Daemon.DaemonSolutionState _solutionState;

    public GetProjectGraphTool(Daemon.DaemonSolutionState solutionState)
    {
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "get_project_graph",
        Description: "Get the full project graph including dependencies and runnable heads.",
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

            var graph = _solutionState.Graph;
            var dependencyMap = new Dictionary<string, object>();

            foreach (var project in graph.Projects)
            {
                var deps = graph.GetDependencies(project.Path);
                dependencyMap[project.Path] = deps.Select(d => new { d.Path, d.Name }).ToList();
            }

            var result = new
            {
                Projects = graph.Projects.Select(p => new { p.Path, p.Name, p.TargetFrameworks, p.OutputType, p.IsExecutable }).ToList(),
                Dependencies = dependencyMap,
                Runnable = graph.GetRunnableHeads().Select(p => new { p.Path, p.Name }).ToList()
            };

            return Task.FromResult(new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(result) }));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to get project graph: {ex.Message}") }));
        }
    }
}
