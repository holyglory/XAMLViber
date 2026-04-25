using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class RestartCommand : Command
{
    public RestartCommand() : base("restart", "Restart a process (M2).") { }
}
