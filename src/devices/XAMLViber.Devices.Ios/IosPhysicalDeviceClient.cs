namespace XAMLViber.Devices.Ios;

/// <summary>
/// Wraps libimobiledevice / Apple Mobile Device framework tools for physical iOS devices.
/// </summary>
public sealed class IosPhysicalDeviceClient
{
    public Task<IReadOnlyList<IosDeviceInfo>> ListAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<int> TunnelPortAsync(string udid, int devicePort, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task InstallAsync(string udid, string ipaPath, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public IAsyncEnumerable<string> SyslogAsync(string udid, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}

public sealed record IosDeviceInfo(string Udid, string Name, string ProductType, string OsVersion, bool IsConnected);
