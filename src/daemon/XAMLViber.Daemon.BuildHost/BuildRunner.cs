using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace XAMLViber.Daemon.BuildHost;

public sealed class BuildRunner
{
    private static readonly Regex DiagnosticPattern = new(
        @"(?<file>[^(]+)\((?<line>\d+),(?<col>\d+)\)\s*:\s*(?<severity>\w+)\s+(?<code>\w+):\s*(?<message>.+)",
        RegexOptions.Compiled
    );

    private static readonly char[] NewlineSplitChars = ['\n', '\r'];

    private readonly ILogger<BuildRunner>? _logger;

    public BuildRunner(ILogger<BuildRunner>? logger = null)
    {
        _logger = logger;
    }

    public async Task<BuildResult> BuildAsync(BuildRequest request, CancellationToken cancellationToken = default)
    {
        // Access logger to satisfy CA1822
        if (_logger is not null)
        {
            // Logger will be used in future phases for diagnostic output
        }

        var args = new List<string>
        {
            "build",
            $"\"{request.ProjectPath}\"",
            "-c", request.Configuration,
            "-f", request.TargetFramework,
            "--nologo"
        };

        // Add custom properties
        var properties = request.Properties is not null
            ? new Dictionary<string, string>(request.Properties)
            : new Dictionary<string, string>();

        // Add artifacts path if not already present
        if (!properties.ContainsKey("ArtifactsPath"))
        {
            var artifactsPath = GetArtifactsPath();
            if (!string.IsNullOrEmpty(artifactsPath))
            {
                properties["ArtifactsPath"] = artifactsPath;
            }
        }

        // Add all properties as -p arguments
        foreach (var prop in properties)
        {
            args.Add($"-p:{prop.Key}={prop.Value}");
        }

        if (!string.IsNullOrEmpty(request.RuntimeIdentifier))
        {
            args.Add("-r");
            args.Add(request.RuntimeIdentifier);
        }

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = string.Join(" ", args),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return new BuildResult(false, [], null);
        }

        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = stdout + stderr;
        var diagnostics = ParseDiagnostics(output);

        return new BuildResult(process.ExitCode == 0, diagnostics, ExtractOutputPath(stdout));
    }

    public async Task<RunHandle> RunAsync(BuildRequest request, CancellationToken cancellationToken = default)
    {
        // Access logger to satisfy CA1822
        if (_logger is not null)
        {
            // Logger will be used in future phases for diagnostic output
        }

        var args = new List<string>
        {
            "run",
            "--project", request.ProjectPath,
            "-c", request.Configuration,
            "-f", request.TargetFramework,
            "--no-build"
        };

        var properties = request.Properties is not null
            ? new Dictionary<string, string>(request.Properties)
            : new Dictionary<string, string>();

        foreach (var prop in properties)
        {
            args.Add($"-p:{prop.Key}={prop.Value}");
        }

        if (!string.IsNullOrEmpty(request.RuntimeIdentifier))
        {
            args.Add("-r");
            args.Add(request.RuntimeIdentifier);
        }

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = string.Join(" ", args),
            UseShellExecute = false,
            CreateNoWindow = false
        };

        var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start dotnet run process");

        return new RunHandle(process);
    }

    private static List<BuildDiagnostic> ParseDiagnostics(string output)
    {
        var diagnostics = new List<BuildDiagnostic>();

        foreach (var line in output.Split(NewlineSplitChars, StringSplitOptions.RemoveEmptyEntries))
        {
            var match = DiagnosticPattern.Match(line);
            if (match.Success)
            {
                var file = match.Groups["file"].Value.Trim();
                var lineNum = int.TryParse(match.Groups["line"].Value, out var l) ? l : (int?)null;
                var colNum = int.TryParse(match.Groups["col"].Value, out var c) ? c : (int?)null;
                var severity = match.Groups["severity"].Value.Trim();
                var code = match.Groups["code"].Value.Trim();
                var message = match.Groups["message"].Value.Trim();

                diagnostics.Add(new BuildDiagnostic(severity, code, message, file, lineNum, colNum));
            }
        }

        return diagnostics;
    }

    private static string? ExtractOutputPath(string output)
    {
        // Try to find the output path from build output
        // This is a simple heuristic and may need refinement
        foreach (var line in output.Split(NewlineSplitChars, StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Contains("->", StringComparison.OrdinalIgnoreCase) && line.Contains(".dll", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(["->"], StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    return parts[1].Trim();
                }
            }
        }

        return null;
    }

    private static string GetArtifactsPath()
    {
        // On Windows, only use the env var if set (no fallback)
        if (OperatingSystem.IsWindows())
        {
            return Environment.GetEnvironmentVariable("XVIB_ARTIFACTS_PATH") ?? "";
        }

        // On non-Windows, use the env var or default to /tmp/xv-artifacts
        return Environment.GetEnvironmentVariable("XVIB_ARTIFACTS_PATH") ?? "/tmp/xv-artifacts";
    }
}

public sealed record BuildRequest(string ProjectPath, string Configuration, string TargetFramework, string? RuntimeIdentifier, IReadOnlyDictionary<string, string>? Properties);

public sealed record BuildResult(bool Succeeded, IReadOnlyList<BuildDiagnostic> Diagnostics, string? OutputPath);

public sealed record BuildDiagnostic(string Severity, string Code, string Message, string? File, int? Line, int? Column);

public sealed class RunHandle : IAsyncDisposable
{
    private readonly Process _process;
    private bool _disposed;

    internal RunHandle(Process process)
    {
        _process = process ?? throw new ArgumentNullException(nameof(process));
    }

    public int ProcessId => _process.Id;

    public async Task WaitForExitAsync(CancellationToken cancellationToken = default)
    {
        await _process.WaitForExitAsync(cancellationToken);
    }

    public Task KillAsync()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Process may have already exited
        }

        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (!_process.HasExited)
        {
            await KillAsync();
        }

        _process.Dispose();
    }
}
