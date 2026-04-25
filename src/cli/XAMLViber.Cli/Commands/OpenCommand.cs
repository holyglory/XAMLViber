using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class OpenCommand : Command
{
    public OpenCommand() : base("open", "Open a solution file (M2).") { }
}
