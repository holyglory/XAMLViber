using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class DiagnosticsCommand : Command
{
    public DiagnosticsCommand() : base("diagnostics", "Get diagnostics (M2).") { }
}
