namespace XAMLViber.Daemon.BuildHost;

public sealed class ProjectGraph
{
    private readonly IReadOnlyList<ProjectDescriptor> _projects;
    private readonly Dictionary<string, ProjectDescriptor> _projectsByPath;

    internal ProjectGraph(List<ProjectDescriptor> projects, Dictionary<string, ProjectDescriptor> projectsByPath)
    {
        _projects = projects.AsReadOnly();
        _projectsByPath = projectsByPath;
    }

    public IReadOnlyList<ProjectDescriptor> Projects => _projects;

    public IReadOnlyList<ProjectDescriptor> GetDependencies(string projectPath)
    {
        if (!_projectsByPath.TryGetValue(projectPath, out var project))
            return [];

        var deps = new List<ProjectDescriptor>();
        foreach (var refPath in project.ProjectReferences)
        {
            if (_projectsByPath.TryGetValue(refPath, out var refProject))
            {
                deps.Add(refProject);
            }
        }

        return deps.AsReadOnly();
    }

    public IReadOnlyList<ProjectDescriptor> GetRunnableHeads()
    {
        return _projects.Where(p => p.IsExecutable).ToList().AsReadOnly();
    }
}

public sealed record ProjectDescriptor(
    string Path,
    string Name,
    IReadOnlyList<string> TargetFrameworks,
    string? OutputType,
    bool IsExecutable,
    IReadOnlyList<string> ProjectReferences);
