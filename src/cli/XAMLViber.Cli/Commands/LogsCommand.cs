using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class LogsCommand : Command
{
    public LogsCommand() : base("logs", "Tail logs (M9).") { }
}
