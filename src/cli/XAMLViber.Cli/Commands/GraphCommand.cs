using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class GraphCommand : Command
{
    public GraphCommand() : base("graph", "Get project graph (M2).") { }
}
