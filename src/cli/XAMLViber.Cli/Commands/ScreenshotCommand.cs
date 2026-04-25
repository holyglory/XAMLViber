using System.CommandLine;

namespace XAMLViber.Cli.Commands;

public sealed class ScreenshotCommand : Command
{
    public ScreenshotCommand() : base("screenshot", "Capture a screenshot (M1).") { }
}
