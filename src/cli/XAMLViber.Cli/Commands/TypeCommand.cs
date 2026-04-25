using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class TypeCommand : Command
{
    public TypeCommand() : base("type", "Type text into an element (M1).") { }
}
