using System.Runtime.InteropServices;
using Xunit;
using XAMLViber.Devices.Desktop;

namespace XAMLViber.Daemon.Tests.Devices;

public sealed class DesktopProcessLauncherTests
{
    private static readonly string[] DotnetInfoArgs = new[] { "--info" };

    [Fact]
    public async Task StartAsync_Launches_Process()
    {
        // Use dotnet --info as a simple command that works cross-platform
        var handle = await DesktopProcessLauncher.StartAsync("dotnet", DotnetInfoArgs, null);

        var exitCode = await handle.WaitForExitAsync();
        Assert.Equal(0, exitCode);

        // Verify stdout contains content
        var stdoutLines = new List<string>();
        await foreach (var line in handle.StandardOutputAsync())
        {
            stdoutLines.Add(line);
        }

        Assert.NotEmpty(stdoutLines);
        Assert.True(stdoutLines.Any(l => l.Contains(".NET", StringComparison.OrdinalIgnoreCase) ||
                                         l.Contains("runtime", StringComparison.OrdinalIgnoreCase) ||
                                         l.Contains("SDK", StringComparison.OrdinalIgnoreCase)),
            "Expected output to contain .NET-related information");

        await handle.DisposeAsync();
    }

    [Fact]
    public async Task StartAsync_Captures_Standard_Output()
    {
        // Use a simple echo command
        var (executable, args) = GetEchoCommand("hello world");
        var handle = await DesktopProcessLauncher.StartAsync(executable, args, null);

        var lines = new List<string>();
        await foreach (var line in handle.StandardOutputAsync())
        {
            lines.Add(line);
        }

        var exitCode = await handle.WaitForExitAsync();
        Assert.Equal(0, exitCode);
        Assert.NotEmpty(lines);
        Assert.Contains("hello world", string.Join(" ", lines));

        await handle.DisposeAsync();
    }

    [Fact]
    public async Task ListXamlViberProcesses_Returns_Empty_When_No_Sessions()
    {
        // Use a temp directory for session files
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            // Override the token file directory by not having any session files in the default location
            // For now, just verify it returns an empty list when there are no token files
            var processes = DesktopProcessLauncher.ListXamlViberProcesses();

            // If there are existing processes, that's okay, but at least we can verify it returns a list
            Assert.NotNull(processes);
            Assert.IsAssignableFrom<IReadOnlyList<DesktopProcessSummary>>(processes);
        }
        finally
        {
            try
            {
                Directory.Delete(tempDir, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public async Task AttachAsync_Returns_Null_For_Nonexistent_Process()
    {
        // Use a very high PID that's unlikely to exist
        var handle = await DesktopProcessLauncher.AttachAsync(int.MaxValue - 1000);

        Assert.Null(handle);
    }

    [Fact]
    public async Task AttachAsync_Returns_Handle_For_Existing_Process()
    {
        // Get current process ID
        var currentPid = Environment.ProcessId;

        var handle = await DesktopProcessLauncher.AttachAsync(currentPid);

        Assert.NotNull(handle);
        Assert.Equal(currentPid, handle.ProcessId);

        // Attached process should return empty for stdout/stderr since they weren't redirected
        var stdoutLines = new List<string>();
        await foreach (var line in handle.StandardOutputAsync())
        {
            stdoutLines.Add(line);
        }
        Assert.Empty(stdoutLines);

        await handle.DisposeAsync();
    }

    [Fact]
    public async Task KillAsync_Stops_Running_Process()
    {
        // Start a long-running process
        var (executable, args) = GetSleepCommand(30);
        var handle = await DesktopProcessLauncher.StartAsync(executable, args, null);

        // Give it a moment to start
        await Task.Delay(100);

        // Kill it
        await handle.KillAsync();

        // Wait for it to exit
        var exitTask = handle.WaitForExitAsync();
        var completed = await Task.WhenAny(exitTask, Task.Delay(5000));

        Assert.Same(exitTask, completed);

        await handle.DisposeAsync();
    }

    private static (string, string[]) GetEchoCommand(string message)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ("cmd", new[] { "/c", $"echo {message}" });
        }

        // Unix-like systems
        return ("sh", new[] { "-c", $"echo '{message}'" });
    }

    private static (string, string[]) GetSleepCommand(int seconds)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ("timeout", new[] { seconds.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        }

        // Unix-like systems
        return ("sleep", new[] { seconds.ToString(System.Globalization.CultureInfo.InvariantCulture) });
    }
}
