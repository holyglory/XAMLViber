using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;
using XAMLViber.Transport.Mcp;

namespace XAMLViber.Daemon;

/// <summary>
/// Registry of live sessions. One session per running debuggee.
/// </summary>
public sealed class SessionManager
{
    private readonly ConcurrentDictionary<string, Session> _sessions = new();

    public event EventHandler<ISession>? SessionAdded;

    public event EventHandler<ISession>? SessionRemoved;

    public IReadOnlyCollection<ISession> Active => _sessions.Values.Cast<ISession>().ToList().AsReadOnly();

    public async Task<ISession> AttachAsync(Uri runtimeEndpoint, string authToken, CancellationToken cancellationToken = default)
    {
        // 1. Create MCP client and connect
        var client = new McpClient(runtimeEndpoint, authToken);
        await client.ConnectAsync(runtimeEndpoint, cancellationToken).ConfigureAwait(false);

        try
        {
            // 2. Build SessionInfo with platform detection
            var sessionId = Guid.NewGuid().ToString();
            var device = DetectDevice();

            var info = new SessionInfo(
                SessionId: sessionId,
                ProjectName: null,
                TargetFramework: null,
                Device: device,
                State: SessionState.Running,
                StartedAt: DateTimeOffset.UtcNow
            );

            // 3. Create Session
            var session = new Session(info, client);

            // 4. Add to dict
            _sessions.TryAdd(sessionId, session);

            // 5. Fire SessionAdded
            SessionAdded?.Invoke(this, session);

            return session;
        }
        catch
        {
            await client.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public Task<ISession> StartAsync(StartSessionRequest request, CancellationToken cancellationToken = default)
    {
        // M2.P5 scope: daemon-driven build+launch lands in M2.P5
        throw new NotImplementedException("StartAsync not yet implemented; pending M2.P5");
    }

    public async Task StopAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryRemove(sessionId, out var session))
        {
            await session.DisposeAsync().ConfigureAwait(false);
            SessionRemoved?.Invoke(this, session);
        }
    }

    public ISession? Find(string sessionId)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return session;
    }

    private static DeviceInfo DetectDevice()
    {
        DeviceKind kind;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            kind = DeviceKind.DesktopWindows;
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            kind = DeviceKind.DesktopLinux;
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            kind = DeviceKind.DesktopMac;
        }
        else
        {
            kind = DeviceKind.DesktopLinux; // Fallback
        }

        return new DeviceInfo(
            Id: Environment.MachineName,
            DisplayName: Environment.MachineName,
            Kind: kind,
            Platform: RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Windows" :
                      RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "Linux" :
                      RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "macOS" : "Unknown",
            OsVersion: null,
            IsEmulator: false,
            IsConnected: true
        );
    }
}

public sealed record StartSessionRequest(
    string ProjectPath,
    string Configuration,
    string TargetFramework,
    string DeviceId,
    bool AttachDebugger);
