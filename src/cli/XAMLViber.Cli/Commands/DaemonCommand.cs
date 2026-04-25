using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class DaemonCommand : Command
{
    public DaemonCommand() : base("daemon", "Manage daemon process (M2).") { }
}
