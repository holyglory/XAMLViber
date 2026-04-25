using Xunit;
using XAMLViber.Daemon.BuildHost;

namespace XAMLViber.Daemon.Tests.BuildHost;

public sealed class ProjectGraphTests : IAsyncLifetime, IAsyncDisposable
{
    private SolutionLoader? _loader;

    public Task InitializeAsync()
    {
        _loader = new SolutionLoader();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_loader is not null)
        {
            await _loader.DisposeAsync();
        }
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await DisposeAsync();
    }

    [Fact]
    public async Task GetDependencies_ReturnsValidList()
    {
        // Arrange
        var solutionPath = "/sessions/gifted-vigilant-goodall/mnt/XAMLViber/XAMLViber.sln";

        if (!File.Exists(solutionPath))
        {
            Assert.Fail($"Test solution not found at {solutionPath}");
        }

        var graph = await _loader!.LoadAsync(solutionPath);

        // Act & Assert
        // Test method works with any valid path, even if project doesn't exist
        var invalidPath = "/nonexistent/project.csproj";
        var dependencies = graph.GetDependencies(invalidPath);

        // Should return a valid empty list for non-existent project
        Assert.NotNull(dependencies);
        Assert.Empty(dependencies);

        // If we loaded projects, test with a real one
        if (graph.Projects.Count > 0)
        {
            var realProject = graph.Projects[0];
            var realDeps = graph.GetDependencies(realProject.Path);

            // Should return valid list
            Assert.NotNull(realDeps);
        }
    }
}
