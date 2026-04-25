using Xunit;
using XAMLViber.Daemon.BuildHost;

namespace XAMLViber.Daemon.Tests.BuildHost;

public sealed class BuildRunnerTests : IAsyncLifetime
{
    private string? _tempDirectory;
    private readonly BuildRunner _buildRunner = new();

    public Task InitializeAsync()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"xvib-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_tempDirectory is not null && Directory.Exists(_tempDirectory))
        {
            // Clean up any running processes before deleting directory
            await Task.Delay(100);
            try
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public async Task BuildAsync_SucceedsForValidProject()
    {
        // Arrange
        var projectDir = Path.Combine(_tempDirectory!, "SimpleProject");
        Directory.CreateDirectory(projectDir);

        var csprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Library</OutputType>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """;

        var csprojPath = Path.Combine(projectDir, "SimpleProject.csproj");
        File.WriteAllText(csprojPath, csprojContent);

        var codeFile = Path.Combine(projectDir, "Class1.cs");
        File.WriteAllText(codeFile, "public class Class1 { }");

        // Act
        var request = new BuildRequest(
            ProjectPath: csprojPath,
            Configuration: "Debug",
            TargetFramework: "net10.0",
            RuntimeIdentifier: null,
            Properties: null
        );

        var result = await _buildRunner.BuildAsync(request);

        // Assert
        Assert.True(result.Succeeded, $"Build failed with diagnostics: {string.Join("; ", result.Diagnostics.Select(d => d.Message))}");
        Assert.DoesNotContain(result.Diagnostics, d => d.Severity.Equals("error", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task BuildAsync_FailsForProjectWithCompileError()
    {
        // Arrange
        var projectDir = Path.Combine(_tempDirectory!, "BrokenProject");
        Directory.CreateDirectory(projectDir);

        var csprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Library</OutputType>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """;

        var csprojPath = Path.Combine(projectDir, "BrokenProject.csproj");
        File.WriteAllText(csprojPath, csprojContent);

        var codeFile = Path.Combine(projectDir, "Broken.cs");
        File.WriteAllText(codeFile, "this is not valid c#");

        // Act
        var request = new BuildRequest(
            ProjectPath: csprojPath,
            Configuration: "Debug",
            TargetFramework: "net10.0",
            RuntimeIdentifier: null,
            Properties: null
        );

        var result = await _buildRunner.BuildAsync(request);

        // Assert
        Assert.False(result.Succeeded);
        var errorDiagnostics = result.Diagnostics.Where(d => d.Severity.Equals("error", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.NotEmpty(errorDiagnostics);
        Assert.True(errorDiagnostics.Any(d => !string.IsNullOrEmpty(d.File)), "At least one error should have a file path");
        Assert.True(errorDiagnostics.Any(d => d.Line.HasValue), "At least one error should have a line number");
    }
}
