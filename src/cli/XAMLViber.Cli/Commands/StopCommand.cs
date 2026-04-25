using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class StopCommand : Command
{
    public StopCommand() : base("stop", "Stop a process (M2).") { }
}
