using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Devices.Android;

public sealed class AndroidDeviceBridge : IDeviceBridge
{
    public AndroidDeviceBridge(AdbClient adb, AndroidEmulatorManager emulators) => throw new NotImplementedException();

    public DeviceKind SupportedKind => DeviceKind.AndroidEmulator;

    public Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<DeviceInfo> StartEmulatorAsync(string profile, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task DeployAsync(string deviceId, DeployRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<int> ForwardPortAsync(string deviceId, int devicePort, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<string> InstallAsync(string deviceId, string packagePath, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
