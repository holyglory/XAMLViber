using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class ElementCommand : Command
{
    public ElementCommand() : base("element", "Get element details (M1).") { }
}
