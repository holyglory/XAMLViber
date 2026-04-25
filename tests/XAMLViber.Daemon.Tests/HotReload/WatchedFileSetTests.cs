using Xunit;
using XAMLViber.Daemon.HotReload;

namespace XAMLViber.Daemon.Tests.HotReload;

public sealed class WatchedFileSetTests
{
    [Fact]
    public async Task Changed_Fires_When_File_Modified()
    {
        // Arrange
        using var tempDir = new TempDirectory();
        var watcher = new WatchedFileSet([tempDir.Path], TimeSpan.FromMilliseconds(100));

        var changed = false;
        FileChangedEventArgs? eventArgs = null;

        watcher.Changed += (_, args) =>
        {
            changed = true;
            eventArgs = args;
        };

        // Act
        var testFile = Path.Combine(tempDir.Path, "test.xaml");
        await File.WriteAllTextAsync(testFile, "<Window />");

        // Wait for debounce to elapse
        await Task.Delay(500);

        // Assert
        Assert.True(changed, "Changed event should have fired");
        Assert.NotNull(eventArgs);
        Assert.Equal(testFile, eventArgs.Path);
    }

    [Fact]
    public async Task Changed_Debounces_Rapid_Events()
    {
        // Arrange
        using var tempDir = new TempDirectory();
        var watcher = new WatchedFileSet([tempDir.Path], TimeSpan.FromMilliseconds(200));

        var fireCount = 0;
        watcher.Changed += (_, _) => Interlocked.Increment(ref fireCount);

        var testFile = Path.Combine(tempDir.Path, "test.cs");

        // Act
        for (var i = 0; i < 10; i++)
        {
            await File.WriteAllTextAsync(testFile, $"// Version {i}");
            await Task.Delay(20); // Rapid writes within debounce window
        }

        // Wait for final debounce to elapse
        await Task.Delay(500);

        // Assert - should fire only once (maybe 2 times due to timing variance)
        Assert.True(fireCount <= 2, $"Expected 1-2 fires but got {fireCount}");
    }

    [Fact]
    public async Task DisposeAsync_Stops_Event_Delivery()
    {
        // Arrange
        using var tempDir = new TempDirectory();
        var watcher = new WatchedFileSet([tempDir.Path], TimeSpan.FromMilliseconds(100));

        var changed = false;
        watcher.Changed += (_, _) => changed = true;

        var testFile = Path.Combine(tempDir.Path, "test.xaml");

        // Act
        await watcher.DisposeAsync();
        await File.WriteAllTextAsync(testFile, "<Window />");
        await Task.Delay(500);

        // Assert
        Assert.False(changed, "Changed event should not fire after dispose");
    }

    [Fact]
    public async Task Ignores_Non_Tracked_Files()
    {
        // Arrange
        using var tempDir = new TempDirectory();
        var watcher = new WatchedFileSet([tempDir.Path], TimeSpan.FromMilliseconds(100));

        var changed = false;
        watcher.Changed += (_, _) => changed = true;

        // Act
        var testFile = Path.Combine(tempDir.Path, "test.txt");
        await File.WriteAllTextAsync(testFile, "ignored");
        await Task.Delay(500);

        // Assert
        Assert.False(changed, "Changed event should not fire for non-tracked file types");
    }

    [Fact]
    public async Task Tracks_Xaml_Cs_Razor_Json_Files()
    {
        // Arrange
        using var tempDir = new TempDirectory();
        var watcher = new WatchedFileSet([tempDir.Path], TimeSpan.FromMilliseconds(100));

        var eventPaths = new List<string>();
        var lockObj = new object();
        watcher.Changed += (_, args) =>
        {
            lock (lockObj)
            {
                eventPaths.Add(args.Path);
            }
        };

        var xamlFile = Path.Combine(tempDir.Path, "test.xaml");
        var csFile = Path.Combine(tempDir.Path, "test.cs");
        var razorFile = Path.Combine(tempDir.Path, "test.razor");
        var jsonFile = Path.Combine(tempDir.Path, "test.json");

        // Act
        await File.WriteAllTextAsync(xamlFile, "");
        await Task.Delay(250);
        await File.WriteAllTextAsync(csFile, "");
        await Task.Delay(250);
        await File.WriteAllTextAsync(razorFile, "");
        await Task.Delay(250);
        await File.WriteAllTextAsync(jsonFile, "");
        await Task.Delay(250);

        // Assert
        Assert.Equal(4, eventPaths.Count);

        await watcher.DisposeAsync();
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; }

        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(Path);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                    Directory.Delete(Path, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}
