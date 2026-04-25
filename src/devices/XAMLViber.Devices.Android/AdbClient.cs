namespace XAMLViber.Devices.Android;

/// <summary>
/// Thin wrapper around the adb executable. Uses process-level invocation; does not require the
/// adb server library to be available as a native dependency.
/// </summary>
public sealed class AdbClient
{
    public AdbClient(string? adbExecutablePath = null) => throw new NotImplementedException();

    public Task<IReadOnlyList<AdbDevice>> ListDevicesAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<int> ForwardAsync(string deviceSerial, int devicePort, int? hostPort = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task InstallAsync(string deviceSerial, string apkPath, bool reinstall, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public IAsyncEnumerable<string> LogcatAsync(string deviceSerial, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}

public sealed record AdbDevice(string Serial, string State, bool IsEmulator);
