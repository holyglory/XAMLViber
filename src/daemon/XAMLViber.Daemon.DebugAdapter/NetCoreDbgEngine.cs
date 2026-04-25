using System.Diagnostics;

namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// IDebugEngine implementation using netcoredbg.
/// This engine ships with the daemon and is available by default.
/// </summary>
public sealed class NetCoreDbgEngine : IDebugEngine
{
    private readonly NetCoreDbgEngineOptions _options;
    private Process? _process;
    private DapClient? _dapClient;
    private bool _isRunning;

    public string Name => "netcoredbg";

    public DebugEngineCapabilities Capabilities => new(
        SupportsConditionalBreakpoints: true,
        SupportsFunctionBreakpoints: true,
        SupportsEditAndContinue: false,
        SupportsAsyncStacks: true,
        SupportsDataBreakpoints: false);

    public bool IsRunning => _isRunning;

    public event EventHandler<DebugEventArgs>? StoppedEvent;
    public event EventHandler<DebugEventArgs>? ContinuedEvent;
    public event EventHandler<DebugEventArgs>? ExitedEvent;

    public NetCoreDbgEngine(NetCoreDbgEngineOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task LaunchAsync(string executablePath, string[] args, CancellationToken ct)
    {
        var binaryPath = ResolveBinaryPath();
        _process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = binaryPath,
                Arguments = "--interpreter=vscode",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        if (!_process.Start())
            throw new InvalidOperationException("Failed to start netcoredbg process.");

        _isRunning = true;
        _dapClient = new DapClient(_process.StandardOutput.BaseStream, _process.StandardInput.BaseStream);

        // Initialize DAP
        var initResp = await _dapClient.SendAsync<InitializeResponse>("initialize", new { adapterID = "netcoredbg" }, ct).ConfigureAwait(false);

        // Launch
        await _dapClient.SendAsync<object>("launch", new
        {
            program = executablePath,
            args = args,
            stopOnEntry = false,
            console = "integratedTerminal"
        }, ct).ConfigureAwait(false);

        // Start event loop
        _ = EventLoopAsync(ct);
    }

    public async Task AttachAsync(int processId, CancellationToken ct)
    {
        var binaryPath = ResolveBinaryPath();
        _process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = binaryPath,
                Arguments = "--interpreter=vscode",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        if (!_process.Start())
            throw new InvalidOperationException("Failed to start netcoredbg process.");

        _isRunning = true;
        _dapClient = new DapClient(_process.StandardOutput.BaseStream, _process.StandardInput.BaseStream);

        // Initialize DAP
        await _dapClient.SendAsync<InitializeResponse>("initialize", new { adapterID = "netcoredbg" }, ct).ConfigureAwait(false);

        // Attach
        await _dapClient.SendAsync<object>("attach", new { processId }, ct).ConfigureAwait(false);

        // Start event loop
        _ = EventLoopAsync(ct);
    }

    public async Task DetachAsync(CancellationToken ct)
    {
        if (_dapClient != null)
        {
            await _dapClient.SendAsync<object>("disconnect", null, ct).ConfigureAwait(false);
        }

        _isRunning = false;

        if (_process != null && !_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task<BreakpointResult> SetBreakpointAsync(string file, int line, string? condition, CancellationToken ct)
    {
        if (_dapClient == null)
            throw new InvalidOperationException("Engine not initialized.");

        var response = await _dapClient.SendAsync<SetBreakpointsResponse>("setBreakpoints", new
        {
            source = new { path = file },
            breakpoints = new[] { new { line, condition } }
        }, ct).ConfigureAwait(false);

        var bp = response.breakpoints.FirstOrDefault()
                 ?? throw new InvalidOperationException("No breakpoint in response.");

        return new BreakpointResult(
            bp.id?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? Guid.NewGuid().ToString(),
            bp.verified,
            bp.message);
    }

    public async Task ContinueAsync(int? threadId, CancellationToken ct)
    {
        if (_dapClient == null)
            throw new InvalidOperationException("Engine not initialized.");

        await _dapClient.SendAsync<object>("continue", new { threadId }, ct).ConfigureAwait(false);
    }

    public async Task StepAsync(int? threadId, StepKind kind, CancellationToken ct)
    {
        if (_dapClient == null)
            throw new InvalidOperationException("Engine not initialized.");

        var command = kind switch
        {
            StepKind.Over => "next",
            StepKind.Into => "stepIn",
            StepKind.Out => "stepOut",
            _ => throw new ArgumentException($"Unknown step kind: {kind}", nameof(kind))
        };

        await _dapClient.SendAsync<object>(command, new { threadId }, ct).ConfigureAwait(false);
    }

    public async Task<EvaluateResult> EvaluateAsync(string expression, int? frameId, CancellationToken ct)
    {
        if (_dapClient == null)
            throw new InvalidOperationException("Engine not initialized.");

        var response = await _dapClient.SendAsync<EvaluateResponse>("evaluate", new
        {
            expression,
            frameId,
            context = "watch"
        }, ct).ConfigureAwait(false);

        return new EvaluateResult(response.result, response.type);
    }

    public async Task<IReadOnlyList<StackFrame>> GetStackAsync(int threadId, CancellationToken ct)
    {
        if (_dapClient == null)
            throw new InvalidOperationException("Engine not initialized.");

        var response = await _dapClient.SendAsync<StackTraceResponse>("stackTrace", new { threadId }, ct).ConfigureAwait(false);

        return response.stackFrames.Select(f => new StackFrame(
            f.id,
            f.name,
            f.source?.path,
            f.line,
            f.column)).ToList();
    }

    public async Task<IReadOnlyList<Variable>> GetLocalsAsync(int frameId, CancellationToken ct)
    {
        if (_dapClient == null)
            throw new InvalidOperationException("Engine not initialized.");

        // First get the scopes
        var scopesResp = await _dapClient.SendAsync<ScopesResponse>("scopes", new { frameId }, ct).ConfigureAwait(false);
        var localsScope = scopesResp.scopes.FirstOrDefault(s => s.name == "Locals")
                          ?? throw new InvalidOperationException("No Locals scope found.");

        // Then get the variables
        var varsResp = await _dapClient.SendAsync<VariablesResponse>("variables", new { variablesReference = localsScope.variablesReference }, ct).ConfigureAwait(false);

        return varsResp.variables.Select(v => new Variable(v.name, v.value, v.type)).ToList();
    }

    private string ResolveBinaryPath()
    {
        if (!string.IsNullOrEmpty(_options.BinaryPath))
            return _options.BinaryPath;

        var envPath = Environment.GetEnvironmentVariable("NETCOREDBG_PATH");
        if (!string.IsNullOrEmpty(envPath))
            return envPath;

        var inPath = TryFindInPath("netcoredbg");
        if (inPath != null)
            return inPath;

        throw new FileNotFoundException(
            "netcoredbg binary not found. Please ensure netcoredbg is installed and on your PATH, " +
            "or set the NETCOREDBG_PATH environment variable. " +
            "See https://github.com/Samsung/netcoredbg for installation instructions.");
    }

    private static string? TryFindInPath(string executable)
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            var candidate = Path.Combine(dir, executable);
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    private async Task EventLoopAsync(CancellationToken ct)
    {
        try
        {
            if (_dapClient == null)
                return;

            await foreach (var evt in _dapClient.EventsAsync(ct))
            {
                switch (evt.Type)
                {
                    case "stopped":
                        var threadId = evt.Body.TryGetProperty("threadId", out var tid) ? tid.GetInt32() : (int?)null;
                        var reason = evt.Body.TryGetProperty("reason", out var r) ? r.GetString() : null;
                        StoppedEvent?.Invoke(this, new DebugEventArgs { ThreadId = threadId, Reason = reason });
                        break;

                    case "continued":
                        threadId = evt.Body.TryGetProperty("threadId", out var ctid) ? ctid.GetInt32() : (int?)null;
                        ContinuedEvent?.Invoke(this, new DebugEventArgs { ThreadId = threadId });
                        break;

                    case "exited":
                        var code = evt.Body.TryGetProperty("exitCode", out var ec) ? ec.GetInt32() : (int?)null;
                        ExitedEvent?.Invoke(this, new DebugEventArgs { ExitCode = code });
                        _isRunning = false;
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DetachAsync(CancellationToken.None).ConfigureAwait(false);
        if (_dapClient != null)
        {
            await _dapClient.DisposeAsync().ConfigureAwait(false);
        }
        _process?.Dispose();
    }

    // DAP response types
    private sealed record InitializeResponse(DapCapabilities capabilities);
    private sealed record DapCapabilities;
    private sealed record SetBreakpointsResponse(BreakpointInfo[] breakpoints);
    private sealed record BreakpointInfo(int? id, bool verified, string? message);
    private sealed record EvaluateResponse(string result, string? type);
    private sealed record StackTraceResponse(StackTraceFrame[] stackFrames);
    private sealed record StackTraceFrame(int id, string name, SourceInfo? source, int? line, int? column);
    private sealed record SourceInfo(string? path);
    private sealed record ScopesResponse(ScopeInfo[] scopes);
    private sealed record ScopeInfo(string name, int variablesReference);
    private sealed record VariablesResponse(VariableInfo[] variables);
    private sealed record VariableInfo(string name, string value, string? type);
}

public sealed record NetCoreDbgEngineOptions(string? BinaryPath = null, string? AdditionalArgs = null) : IDebugEngineOptions;
