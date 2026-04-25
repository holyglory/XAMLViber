using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class AttachCommand : Command
{
    public AttachCommand() : base("attach", "Attach to a process (M2).") { }
}
