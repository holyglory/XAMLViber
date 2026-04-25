using XAMLViber.Daemon.BuildHost;

namespace XAMLViber.Daemon;

/// <summary>
/// Singleton that holds the current solution state in the daemon.
/// Solution tools (open, list_projects, get_project_graph, get_diagnostics)
/// all depend on and update this state.
/// </summary>
public sealed class DaemonSolutionState
{
    public string? SolutionPath { get; set; }

    public ProjectGraph? Graph { get; set; }
}
