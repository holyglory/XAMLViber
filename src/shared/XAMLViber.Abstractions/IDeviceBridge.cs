using XAMLViber.Protocol.Dto;

namespace XAMLViber.Abstractions;

public interface IDeviceBridge
{
    DeviceKind SupportedKind { get; }

    Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken = default);

    Task<DeviceInfo> StartEmulatorAsync(string profile, CancellationToken cancellationToken = default);

    Task DeployAsync(string deviceId, DeployRequest request, CancellationToken cancellationToken = default);

    Task<int> ForwardPortAsync(string deviceId, int devicePort, CancellationToken cancellationToken = default);

    Task<string> InstallAsync(string deviceId, string packagePath, CancellationToken cancellationToken = default);
}

public sealed record DeployRequest(string ProjectPath, string Configuration, string TargetFramework, string? PackageOutputPath);
