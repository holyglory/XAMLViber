using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace XAMLViber.Devices.Desktop;

public sealed class DesktopProcessLauncher
{
    public static async Task<DesktopProcessHandle> StartAsync(string executablePath, string[] args, IReadOnlyDictionary<string, string>? env, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken; // Not used in sync start
        ArgumentNullException.ThrowIfNull(executablePath);
        ArgumentNullException.ThrowIfNull(args);

        var psi = new ProcessStartInfo
        {
            FileName = executablePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = false,
        };

        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        if (env is not null)
        {
            foreach (var (key, value) in env)
            {
                psi.Environment[key] = value;
            }
        }

        var process = Process.Start(psi) ?? throw new InvalidOperationException($"Failed to start process: {executablePath}");

        var handle = new DesktopProcessHandle(process);
        await Task.Yield();
        return handle;
    }

    public static Task<DesktopProcessHandle?> AttachAsync(int processId, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken; // Not used for attach
        try
        {
            var process = Process.GetProcessById(processId);
            var handle = new DesktopProcessHandle(process, attachedOnly: true);
            return Task.FromResult<DesktopProcessHandle?>(handle);
        }
        catch (ArgumentException)
        {
            // Process not found
            return Task.FromResult<DesktopProcessHandle?>(null);
        }
    }

    public static IReadOnlyList<DesktopProcessSummary> ListXamlViberProcesses()
    {
        var tokenDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "XAMLViber");

        if (!Directory.Exists(tokenDir))
        {
            return Array.Empty<DesktopProcessSummary>();
        }

        var summaries = new List<DesktopProcessSummary>();

        foreach (var file in Directory.EnumerateFiles(tokenDir, "session-*.json"))
        {
            try
            {
                // Extract PID from filename: session-12345.json
                var filename = Path.GetFileNameWithoutExtension(file);
                var prefix = "session-";
                if (!filename.StartsWith(prefix, StringComparison.Ordinal) ||
                    !int.TryParse(filename.AsSpan(prefix.Length), out var pid))
                {
                    continue;
                }

                // Verify process is alive
                try
                {
                    var process = Process.GetProcessById(pid);
                    var processName = process.ProcessName;

                    // Try to read endpoint from token file
                    string? endpoint = null;
                    try
                    {
                        var json = File.ReadAllText(file);
                        if (json.Contains("\"endpoint\"", StringComparison.Ordinal))
                        {
                            // Quick regex extract for endpoint
                            var match = Regex.Match(json, @"""endpoint""\s*:\s*""([^""]+)""");
                            if (match.Success)
                            {
                                endpoint = match.Groups[1].Value;
                            }
                        }
                    }
                    catch
                    {
                        // If we can't read the token file, just skip the endpoint
                    }

                    summaries.Add(new DesktopProcessSummary(pid, processName, endpoint));
                }
                catch (ArgumentException)
                {
                    // Process no longer exists, skip it
                }
            }
            catch
            {
                // Ignore malformed token files
            }
        }

        return summaries.AsReadOnly();
    }
}

public sealed record DesktopProcessSummary(int ProcessId, string ProcessName, string? RuntimeEndpoint);

public sealed class DesktopProcessHandle : IAsyncDisposable
{
    private readonly Process _process;
    private readonly bool _attachedOnly;
    private Channel<string>? _stdoutChannel;
    private Channel<string>? _stderrChannel;
    private Task? _stdoutTask;
    private Task? _stderrTask;

    internal DesktopProcessHandle(Process process, bool attachedOnly = false)
    {
        ArgumentNullException.ThrowIfNull(process);
        _process = process;
        _attachedOnly = attachedOnly;

        if (!attachedOnly)
        {
            _stdoutChannel = Channel.CreateUnbounded<string>();
            _stderrChannel = Channel.CreateUnbounded<string>();

            _stdoutTask = ReadStreamAsync(_process.StandardOutput, _stdoutChannel);
            _stderrTask = ReadStreamAsync(_process.StandardError, _stderrChannel);
        }
    }

    public int ProcessId => _process.Id;

    public async IAsyncEnumerable<string> StandardOutputAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_stdoutChannel == null)
        {
            // Process was attached (retro-attach), no stdout available
            yield break;
        }

        await foreach (var line in _stdoutChannel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return line;
        }
    }

    public async IAsyncEnumerable<string> StandardErrorAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_stderrChannel == null)
        {
            // Process was attached (retro-attach), no stderr available
            yield break;
        }

        await foreach (var line in _stderrChannel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return line;
        }
    }

    public async Task<int> WaitForExitAsync(CancellationToken cancellationToken = default)
    {
        await _process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return _process.ExitCode;
    }

    public Task KillAsync()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // Process already exited
        }

        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_process.HasExited)
        {
            _process.Dispose();
            _stdoutChannel?.Writer.TryComplete();
            _stderrChannel?.Writer.TryComplete();
            return;
        }

        // Give process 5 seconds to exit gracefully
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Grace period expired, force kill
            await KillAsync().ConfigureAwait(false);
        }

        _process.Dispose();
        _stdoutChannel?.Writer.TryComplete();
        _stderrChannel?.Writer.TryComplete();
    }

    private static async Task ReadStreamAsync(StreamReader reader, Channel<string> channel)
    {
        try
        {
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                await channel.Writer.WriteAsync(line).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            channel.Writer.TryComplete(ex);
            return;
        }

        channel.Writer.TryComplete();
    }
}
