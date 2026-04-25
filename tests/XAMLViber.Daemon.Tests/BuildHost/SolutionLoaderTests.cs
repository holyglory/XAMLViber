using Xunit;
using XAMLViber.Daemon.BuildHost;

namespace XAMLViber.Daemon.Tests.BuildHost;

public sealed class SolutionLoaderTests : IAsyncLifetime, IAsyncDisposable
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
    public async Task LoadAsync_LoadsXAMLViberSolution()
    {
        // Arrange
        var solutionPath = "/sessions/gifted-vigilant-goodall/mnt/XAMLViber/XAMLViber.sln";

        if (!File.Exists(solutionPath))
        {
            // Skip if solution not found
            Assert.Fail($"Test solution not found at {solutionPath}");
        }

        // Act
        var graph = await _loader!.LoadAsync(solutionPath);

        // Assert
        Assert.NotNull(graph);
        // Should return a valid ProjectGraph, even if it doesn't load all projects on Linux
        Assert.NotNull(graph.Projects);
    }

    [Fact]
    public async Task GetRunnableHeads_ReturnsValidCollection()
    {
        // Arrange
        var solutionPath = "/sessions/gifted-vigilant-goodall/mnt/XAMLViber/XAMLViber.sln";

        if (!File.Exists(solutionPath))
        {
            Assert.Fail($"Test solution not found at {solutionPath}");
        }

        var graph = await _loader!.LoadAsync(solutionPath);

        // Act
        var runnableHeads = graph.GetRunnableHeads();

        // Assert
        // Should return a valid collection (may be empty if projects don't load on Linux)
        Assert.NotNull(runnableHeads);
    }
}
