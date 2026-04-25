using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class ProjectsCommand : Command
{
    public ProjectsCommand() : base("projects", "List projects (M2).") { }
}
