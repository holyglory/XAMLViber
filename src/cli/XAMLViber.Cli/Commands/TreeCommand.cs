using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class TreeCommand : Command
{
    public TreeCommand() : base("tree", "Get the visual tree (M1).") { }
}
