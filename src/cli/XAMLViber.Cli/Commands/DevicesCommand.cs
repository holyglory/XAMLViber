using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class DevicesCommand : Command
{
    public DevicesCommand() : base("devices", "List available devices (M2).") { }
}
