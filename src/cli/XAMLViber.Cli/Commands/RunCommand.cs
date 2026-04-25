using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class RunCommand : Command
{
    public RunCommand() : base("run", "Run a project (M2).") { }
}
