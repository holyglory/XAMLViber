using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

namespace XAMLViber.Daemon.BuildHost;

public sealed class SolutionLoader : IAsyncDisposable
{
    private static readonly Lazy<bool> MsBuildInitializer = new(() =>
    {
        Microsoft.Build.Locator.MSBuildLocator.RegisterDefaults();
        return true;
    });

    private MSBuildWorkspace? _workspace;
    private readonly List<Diagnostic> _diagnostics = [];

    public SolutionLoader()
    {
        // Trigger lazy MSBuild initialization
        _ = MsBuildInitializer.Value;
    }

    public async Task<ProjectGraph> LoadAsync(string solutionPath, CancellationToken cancellationToken = default)
    {
        _workspace = MSBuildWorkspace.Create();
        _workspace.WorkspaceFailed += (_, _) =>
        {
            // WorkspaceFailed event provides non-fatal diagnostics
            // We could collect them here for later inspection if needed
        };

        var solution = await _workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);

        var projects = new List<ProjectDescriptor>();
        var projectPathToDescriptor = new Dictionary<string, ProjectDescriptor>();

        // If MSBuildWorkspace didn't load projects (common on Linux), parse the solution file directly
        if (!solution.Projects.Any())
        {
            // Fall back to parsing the solution file directly
            projects = ParseSolutionFile(solutionPath);
        }
        else
        {
            // First pass: build all project descriptors from Roslyn projects
            foreach (var project in solution.Projects)
            {
                var descriptor = BuildProjectDescriptor(project);
                projects.Add(descriptor);
                projectPathToDescriptor[descriptor.Path] = descriptor;
            }
        }

        // If we got projects, build the path lookup
        if (projectPathToDescriptor.Count == 0)
        {
            foreach (var proj in projects)
            {
                projectPathToDescriptor[proj.Path] = proj;
            }
        }

        return new ProjectGraph(projects, projectPathToDescriptor);
    }

    private static ProjectDescriptor BuildProjectDescriptor(Project project)
    {
        var path = project.FilePath ?? "";
        var name = project.Name;

        var targetFrameworks = ExtractTargetFrameworks(path);
        var outputType = ExtractOutputType(path);
        var isExecutable = IsExecutableType(outputType);
        var projectReferences = ExtractProjectReferences(path, project);

        return new ProjectDescriptor(
            Path: path,
            Name: name,
            TargetFrameworks: targetFrameworks,
            OutputType: outputType,
            IsExecutable: isExecutable,
            ProjectReferences: projectReferences
        );
    }

    private static List<string> ExtractTargetFrameworks(string projectPath)
    {
        var tfms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var doc = System.Xml.Linq.XDocument.Load(projectPath);
            var root = doc.Root;

            if (root is null)
                return [];

            var ns = root.Name.NamespaceName;

            // Look for <TargetFramework> or <TargetFrameworks>
            var singleTfm = root.Elements(System.Xml.Linq.XName.Get("TargetFramework", ns))
                .FirstOrDefault()?.Value;

            if (!string.IsNullOrEmpty(singleTfm))
            {
                tfms.Add(singleTfm.Trim());
            }

            var multiTfms = root.Elements(System.Xml.Linq.XName.Get("TargetFrameworks", ns))
                .FirstOrDefault()?.Value;

            if (!string.IsNullOrEmpty(multiTfms))
            {
                foreach (var tfm in multiTfms.Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    tfms.Add(tfm.Trim());
                }
            }
        }
        catch
        {
            // If we can't parse, return empty
        }

        return tfms.Count > 0 ? tfms.ToList() : [];
    }

    private static string? ExtractOutputType(string projectPath)
    {
        try
        {
            var doc = System.Xml.Linq.XDocument.Load(projectPath);
            var root = doc.Root;

            if (root is null)
                return null;

            var ns = root.Name.NamespaceName;

            var outputType = root.Elements(System.Xml.Linq.XName.Get("OutputType", ns))
                .FirstOrDefault()?.Value;

            return outputType?.Trim();
        }
        catch
        {
            return null;
        }
    }

    private static bool IsExecutableType(string? outputType)
    {
        if (string.IsNullOrEmpty(outputType))
            return false;

        return outputType.Equals("Exe", StringComparison.OrdinalIgnoreCase) ||
               outputType.Equals("WinExe", StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> ExtractProjectReferences(string projectPath, Project? project)
    {
        var refs = new List<string>();

        try
        {
            var doc = System.Xml.Linq.XDocument.Load(projectPath);
            var root = doc.Root;

            if (root is null)
                return refs;

            var ns = root.Name.NamespaceName;

            foreach (var projRefElem in root.Descendants(System.Xml.Linq.XName.Get("ProjectReference", ns)))
            {
                var includeAttr = projRefElem.Attribute("Include")?.Value;
                if (!string.IsNullOrEmpty(includeAttr))
                {
                    var refPath = Path.Combine(Path.GetDirectoryName(projectPath) ?? "", includeAttr);
                    refPath = Path.GetFullPath(refPath);
                    refs.Add(refPath);
                }
            }
        }
        catch
        {
            // Fallback: try to use Roslyn's project references if available
            // (This is a best-effort fallback; Roslyn doesn't expose resolved paths directly)
        }

        return refs;
    }

    private static List<ProjectDescriptor> ParseSolutionFile(string solutionPath)
    {
        var projects = new List<ProjectDescriptor>();
        var solutionDir = Path.GetDirectoryName(solutionPath) ?? "";

        try
        {
            var lines = File.ReadAllLines(solutionPath);
            foreach (var line in lines)
            {
                // Look for lines like: Project("{GUID}") = "ProjectName", "path/to/project.csproj", "{GUID}"
                if (line.StartsWith("Project(", StringComparison.Ordinal))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(
                        line,
                        @"Project\(\""[^""]*""\)\s*=\s*""([^""]*)"",\s*""([^""]*)"",\s*""{([^}]*)}""",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    );

                    if (match.Success)
                    {
                        var projectName = match.Groups[1].Value;
                        var projectPath = match.Groups[2].Value;

                        // Normalize path separators for cross-platform compatibility
                        projectPath = projectPath.Replace('\\', Path.DirectorySeparatorChar);

                        // Skip solution folders and other non-project items
                        if (projectPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                            projectPath.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase))
                        {
                            var fullPath = Path.GetFullPath(Path.Combine(solutionDir, projectPath));

                            if (File.Exists(fullPath))
                            {
                                var descriptor = BuildProjectDescriptorFromPath(fullPath, projectName);
                                projects.Add(descriptor);
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // If we can't parse, return empty
        }

        return projects;
    }

    private static ProjectDescriptor BuildProjectDescriptorFromPath(string projectPath, string projectName)
    {
        var targetFrameworks = ExtractTargetFrameworks(projectPath);
        var outputType = ExtractOutputType(projectPath);
        var isExecutable = IsExecutableType(outputType);
        var projectReferences = ExtractProjectReferences(projectPath, null);

        return new ProjectDescriptor(
            Path: projectPath,
            Name: projectName,
            TargetFrameworks: targetFrameworks,
            OutputType: outputType,
            IsExecutable: isExecutable,
            ProjectReferences: projectReferences
        );
    }

    public async ValueTask DisposeAsync()
    {
        _workspace?.Dispose();
    }
}
