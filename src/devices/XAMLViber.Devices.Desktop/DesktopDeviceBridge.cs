using System.Runtime.InteropServices;
using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Devices.Desktop;

public sealed class DesktopDeviceBridge : IDeviceBridge
{
    private readonly DesktopProcessLauncher _launcher;

    public DesktopDeviceBridge(DesktopProcessLauncher launcher)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        _launcher = launcher;
    }

    public DeviceKind SupportedKind => GetCurrentPlatformKind();

    public Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken = default)
    {
        var machineName = Environment.MachineName;
        var displayName = $"Local ({machineName})";
        var platform = RuntimeInformation.OSDescription;
        var osVersion = Environment.OSVersion.Version.ToString();
        var kind = GetCurrentPlatformKind();

        var deviceInfo = new DeviceInfo(
            Id: machineName,
            DisplayName: displayName,
            Kind: kind,
            Platform: platform,
            OsVersion: osVersion,
            IsEmulator: false,
            IsConnected: true);

        return Task.FromResult<IReadOnlyList<DeviceInfo>>(new[] { deviceInfo });
    }

    public Task<DeviceInfo> StartEmulatorAsync(string profile, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Desktop bridge does not support emulator profiles.");
    }

    public Task DeployAsync(string deviceId, DeployRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Desktop deploy is handled by the daemon's BuildHost, not this bridge.");
    }

    public Task<int> ForwardPortAsync(string deviceId, int devicePort, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Loopback needs no port forwarding.");
    }

    public Task<string> InstallAsync(string deviceId, string packagePath, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Desktop bridge does not support package installation.");
    }

    private static DeviceKind GetCurrentPlatformKind()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return DeviceKind.DesktopWindows;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return DeviceKind.DesktopLinux;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return DeviceKind.DesktopMac;
        }

        throw new PlatformNotSupportedException("Current platform is not supported.");
    }
}
