using Xunit;

namespace XAMLViber.Cli.Tests;

/// <summary>
/// CLI arg parsing tests are deferred until a stable System.CommandLine ships.
/// For now, the CLI uses simple string-switch dispatch (see Program.cs).
/// E2E tests in M2.P7 will exercise the dispatch directly.
/// </summary>
public class ArgsParserTests
{
    [Fact]
    public void Placeholder_AlwaysPasses()
    {
        // Placeholder to keep the test project compiling.
        // Real CLI surface validation happens in E2E tests.
        Assert.True(true);
    }
}
