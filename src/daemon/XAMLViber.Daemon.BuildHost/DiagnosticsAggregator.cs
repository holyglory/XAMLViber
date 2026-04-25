using Microsoft.CodeAnalysis;

namespace XAMLViber.Daemon.BuildHost;

public sealed class DiagnosticsAggregator
{
    private readonly SolutionLoader _solutionLoader;

    public DiagnosticsAggregator(SolutionLoader solutionLoader)
    {
        _solutionLoader = solutionLoader ?? throw new ArgumentNullException(nameof(solutionLoader));
    }

    public async Task<IReadOnlyList<BuildDiagnostic>> SnapshotAsync(string projectPath, CancellationToken cancellationToken = default)
    {
        var diagnostics = new List<BuildDiagnostic>();

        // Find the solution file (heuristic: walk up directories until we find .sln)
        var solutionPath = FindSolutionFile(projectPath);
        if (string.IsNullOrEmpty(solutionPath))
        {
            return diagnostics.AsReadOnly();
        }

        try
        {
            var projectGraph = await _solutionLoader.LoadAsync(solutionPath, cancellationToken);
            var project = projectGraph.Projects.FirstOrDefault(p => p.Path == projectPath);

            if (project is null)
            {
                return diagnostics.AsReadOnly();
            }

            // For now, return empty diagnostics. A full implementation would:
            // 1. Open the solution again if needed
            // 2. Get the Project from the solution
            // 3. Iterate through documents
            // 4. Call GetSemanticModelAsync on each document
            // 5. Collect diagnostics
            //
            // Since we don't cache the workspace, this would require another load.
            // For now, we return empty to avoid the overhead.
        }
        catch
        {
            // If we can't load the solution, return empty diagnostics
        }

        return diagnostics.AsReadOnly();
    }

    private static string? FindSolutionFile(string projectPath)
    {
        var directory = Path.GetDirectoryName(projectPath);

        while (!string.IsNullOrEmpty(directory))
        {
            var slnFiles = Directory.EnumerateFiles(directory, "*.sln").FirstOrDefault();
            if (!string.IsNullOrEmpty(slnFiles))
            {
                return slnFiles;
            }

            // Also check for .slnx (newer format)
            var slnxFiles = Directory.EnumerateFiles(directory, "*.slnx").FirstOrDefault();
            if (!string.IsNullOrEmpty(slnxFiles))
            {
                return slnxFiles;
            }

            var parent = Path.GetDirectoryName(directory);
            if (parent == directory)
                break;

            directory = parent;
        }

        return null;
    }
}
