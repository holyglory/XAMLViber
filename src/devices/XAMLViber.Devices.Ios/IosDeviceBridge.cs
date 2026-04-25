using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Devices.Ios;

public sealed class IosDeviceBridge : IDeviceBridge
{
    public IosDeviceBridge(IosSimulatorManager simulators, IosPhysicalDeviceClient physical) => throw new NotImplementedException();

    public DeviceKind SupportedKind => DeviceKind.IosSimulator;

    public Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<DeviceInfo> StartEmulatorAsync(string profile, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task DeployAsync(string deviceId, DeployRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<int> ForwardPortAsync(string deviceId, int devicePort, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<string> InstallAsync(string deviceId, string packagePath, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
