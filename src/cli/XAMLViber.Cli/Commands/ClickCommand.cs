using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class ClickCommand : Command
{
    public ClickCommand() : base("click", "Click an element (M1).") { }
}
