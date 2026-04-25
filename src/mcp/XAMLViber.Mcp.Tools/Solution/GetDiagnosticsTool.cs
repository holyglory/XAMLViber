using XAMLViber.Daemon.BuildHost;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Solution;

public sealed class GetDiagnosticsTool : IMcpTool
{
    private readonly DiagnosticsAggregator _diagnosticsAggregator;
    private readonly Daemon.DaemonSolutionState _solutionState;

    public GetDiagnosticsTool(DiagnosticsAggregator diagnosticsAggregator, Daemon.DaemonSolutionState solutionState)
    {
        _diagnosticsAggregator = diagnosticsAggregator ?? throw new ArgumentNullException(nameof(diagnosticsAggregator));
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "get_diagnostics",
        Description: "Get build diagnostics. If project_path is null, aggregate all projects; if given, just that project.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["project_path"] = new ToolSchema("string", Description: "Project path. If null, aggregate all projects.")
            }));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            if (_solutionState.Graph == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("No solution opened. Call open_solution first.") });
            }

            var projectPath = ToolArgs.GetOptionalString(call.Arguments, "project_path");

            List<BuildDiagnostic> diagnostics = new();

            if (string.IsNullOrEmpty(projectPath))
            {
                // Aggregate all projects
                foreach (var project in _solutionState.Graph.Projects)
                {
                    var diags = await _diagnosticsAggregator.SnapshotAsync(project.Path, cancellationToken)
                        .ConfigureAwait(false);
                    diagnostics.AddRange(diags);
                }
            }
            else
            {
                // Single project
                diagnostics.AddRange(await _diagnosticsAggregator.SnapshotAsync(projectPath, cancellationToken)
                    .ConfigureAwait(false));
            }

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(diagnostics.Select(d => new
                    {
                        d.Severity,
                        d.Code,
                        d.Message,
                        d.File,
                        d.Line,
                        d.Column
                    }).ToList()) });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to get diagnostics: {ex.Message}") });
        }
    }
}
