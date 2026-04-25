using System.Diagnostics;
using System.Text.Json;

namespace XAMLViber.Cli;

/// <summary>
/// Manages daemon process lifecycle: start, stop, status checks.
/// </summary>
public static class DaemonManager
{
    private const string FacadeTokenFilePrefix = "facade-";
    private const int StartupTimeoutSeconds = 10;

    public static async Task<int> StartAsync(int? port, string? tokenFilePath)
    {
        try
        {
            // Find the daemon assembly
            var daemonPath = FindDaemonAssembly();
            if (string.IsNullOrEmpty(daemonPath))
            {
                await Console.Error.WriteLineAsync(
                    "Failed to locate daemon assembly. Set XVIB_DAEMON_PATH environment variable.");
                return 1;
            }

            // Verify it exists
            if (!File.Exists(daemonPath))
            {
                await Console.Error.WriteLineAsync($"Daemon assembly not found: {daemonPath}");
                return 1;
            }

            // Build the daemon command
            var args = new List<string> { daemonPath };
            if (port.HasValue)
            {
                args.Add("--port");
                args.Add(port.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            // Start as background process
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = string.Join(" ", args.Select(a => $"\"{a}\"")),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false
            };

            var process = Process.Start(psi);
            if (process == null)
            {
                await Console.Error.WriteLineAsync("Failed to start daemon process");
                return 1;
            }

            // Wait for token file to appear
            var defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "XAMLViber"
            );

            Directory.CreateDirectory(defaultDir);

            var startTime = DateTime.Now;
            string? tokenFile = null;

            while ((DateTime.Now - startTime).TotalSeconds < StartupTimeoutSeconds)
            {
                var facadeFiles = Directory.GetFiles(defaultDir, $"{FacadeTokenFilePrefix}*.json")
                    .OrderByDescending(f => new FileInfo(f).CreationTimeUtc)
                    .ToList();

                if (facadeFiles.Count > 0)
                {
                    tokenFile = facadeFiles[0];
                    break;
                }

                await Task.Delay(100);
            }

            if (string.IsNullOrEmpty(tokenFile))
            {
                await Console.Error.WriteLineAsync(
                    $"Daemon failed to start (timeout after {StartupTimeoutSeconds}s)");
                return 1;
            }

            // Read and display endpoint
            try
            {
                var json = await File.ReadAllTextAsync(tokenFile);
                var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var endpoint = root.GetProperty("endpoint").GetString();
                var pid = process.Id;

                Console.WriteLine($"Daemon started (pid={pid})");
                Console.WriteLine($"Endpoint: {endpoint}");
                Console.WriteLine($"Token file: {tokenFile}");

                return 0;
            }
            catch (Exception ex)
            {
                await Console.Error.WriteLineAsync($"Failed to read token file: {ex.Message}");
                return 1;
            }
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Failed to start daemon: {ex.Message}");
            return 1;
        }
    }

    public static async Task<int> StopAsync()
    {
        try
        {
            var defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "XAMLViber"
            );

            if (!Directory.Exists(defaultDir))
            {
                await Console.Error.WriteLineAsync("Daemon not running (no token files found)");
                return 0;
            }

            var facadeFiles = Directory.GetFiles(defaultDir, $"{FacadeTokenFilePrefix}*.json")
                .OrderByDescending(f => new FileInfo(f).CreationTimeUtc)
                .ToList();

            if (facadeFiles.Count == 0)
            {
                await Console.Error.WriteLineAsync("Daemon not running");
                return 0;
            }

            foreach (var tokenFile in facadeFiles)
            {
                try
                {
                    // Extract PID from filename: facade-<pid>.json
                    var fileName = Path.GetFileNameWithoutExtension(tokenFile);
                    var pidStr = fileName.Substring(FacadeTokenFilePrefix.Length);

                    if (int.TryParse(pidStr, out var pid))
                    {
                        try
                        {
                            var process = Process.GetProcessById(pid);
                            process.Kill();
                            process.WaitForExit(5000);
                            Console.WriteLine($"Daemon stopped (pid={pid})");
                        }
                        catch (ArgumentException)
                        {
                            // Process already dead
                        }
                    }

                    // Clean up stale token file
                    try
                    {
                        File.Delete(tokenFile);
                    }
                    catch
                    {
                        // Ignore deletion errors
                    }
                }
                catch (Exception ex)
                {
                    await Console.Error.WriteLineAsync($"Error stopping daemon: {ex.Message}");
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Failed to stop daemon: {ex.Message}");
            return 1;
        }
    }

    public static async Task<int> StatusAsync()
    {
        try
        {
            var defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "XAMLViber"
            );

            if (!Directory.Exists(defaultDir))
            {
                Console.WriteLine("Daemon: stopped (no session directory)");
                return 0;
            }

            var facadeFiles = Directory.GetFiles(defaultDir, $"{FacadeTokenFilePrefix}*.json")
                .OrderByDescending(f => new FileInfo(f).CreationTimeUtc)
                .ToList();

            if (facadeFiles.Count == 0)
            {
                Console.WriteLine("Daemon: stopped");
                return 0;
            }

            foreach (var tokenFile in facadeFiles)
            {
                try
                {
                    var fileName = Path.GetFileNameWithoutExtension(tokenFile);
                    var pidStr = fileName.Substring(FacadeTokenFilePrefix.Length);

                    if (int.TryParse(pidStr, out var pid))
                    {
                        try
                        {
                            var process = Process.GetProcessById(pid);
                            var json = await File.ReadAllTextAsync(tokenFile);
                            var doc = JsonDocument.Parse(json);
                            var endpoint = doc.RootElement.GetProperty("endpoint").GetString();

                            Console.WriteLine($"Daemon: running (pid={pid})");
                            Console.WriteLine($"  Endpoint: {endpoint}");
                            Console.WriteLine($"  Token file: {tokenFile}");
                            return 0;
                        }
                        catch (ArgumentException)
                        {
                            // Process is dead, token file is stale
                            Console.WriteLine($"Daemon: stopped (stale token file: {tokenFile})");
                        }
                    }
                }
                catch (Exception ex)
                {
                    await Console.Error.WriteLineAsync($"Error checking status: {ex.Message}");
                }
            }

            return 0;
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Failed to check daemon status: {ex.Message}");
            return 1;
        }
    }

    private static string? FindDaemonAssembly()
    {
        // Check environment variable first
        var envPath = Environment.GetEnvironmentVariable("XVIB_DAEMON_PATH");
        if (!string.IsNullOrEmpty(envPath) && File.Exists(envPath))
            return envPath;

        // Try /tmp/xv-artifacts (standard dev location)
        var tmpPath = "/tmp/xv-artifacts/bin/XAMLViber.Daemon/debug_net10.0/xamlviber-daemon.dll";
        if (File.Exists(tmpPath))
            return tmpPath;

        // Try to find relative to base directory (for deployed apps)
        var baseDir = AppContext.BaseDirectory;
        var artifactPath = Path.Combine(baseDir, "..", "..", "..", "XAMLViber.Daemon", "debug_net10.0", "xamlviber-daemon.dll");
        if (File.Exists(artifactPath))
            return Path.GetFullPath(artifactPath);

        return null;
    }
}
