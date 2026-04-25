using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Daemon;

public sealed class DeviceRegistry
{
    private readonly IReadOnlyList<IDeviceBridge> _bridges;

    public DeviceRegistry(IEnumerable<IDeviceBridge> bridges)
    {
        _bridges = bridges?.ToList().AsReadOnly() ?? throw new ArgumentNullException(nameof(bridges));
    }

    public async Task<IReadOnlyList<DeviceInfo>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        var allDevices = new List<DeviceInfo>();

        foreach (var bridge in _bridges)
        {
            var devices = await bridge.ListDevicesAsync(cancellationToken).ConfigureAwait(false);
            allDevices.AddRange(devices);
        }

        return allDevices.AsReadOnly();
    }

    public IDeviceBridge GetBridge(DeviceKind kind)
    {
        // Match either exact kind or family (e.g., AndroidEmulator → Android bridge)
        var bridge = _bridges.FirstOrDefault(b =>
            b.SupportedKind == kind ||
            IsCompatible(b.SupportedKind, kind)
        );

        return bridge ?? throw new KeyNotFoundException($"No bridge supports device kind: {kind}");
    }

    private static bool IsCompatible(DeviceKind bridgeKind, DeviceKind requestedKind)
    {
        // Desktop bridge supports all desktop kinds
        if (bridgeKind == DeviceKind.DesktopWindows && IsDesktopKind(requestedKind))
            return true;
        if (bridgeKind == DeviceKind.DesktopLinux && IsDesktopKind(requestedKind))
            return true;
        if (bridgeKind == DeviceKind.DesktopMac && IsDesktopKind(requestedKind))
            return true;

        // Android bridge supports all Android kinds
        if (bridgeKind == DeviceKind.AndroidEmulator && IsAndroidKind(requestedKind))
            return true;
        if (bridgeKind == DeviceKind.AndroidPhysical && IsAndroidKind(requestedKind))
            return true;

        // iOS bridge supports all iOS kinds
        if (bridgeKind == DeviceKind.IosSimulator && IsIosKind(requestedKind))
            return true;
        if (bridgeKind == DeviceKind.IosPhysical && IsIosKind(requestedKind))
            return true;
        if (bridgeKind == DeviceKind.MacCatalyst && IsIosKind(requestedKind))
            return true;

        return false;
    }

    private static bool IsDesktopKind(DeviceKind kind) =>
        kind == DeviceKind.DesktopWindows || kind == DeviceKind.DesktopLinux || kind == DeviceKind.DesktopMac;

    private static bool IsAndroidKind(DeviceKind kind) =>
        kind == DeviceKind.AndroidEmulator || kind == DeviceKind.AndroidPhysical;

    private static bool IsIosKind(DeviceKind kind) =>
        kind == DeviceKind.IosSimulator || kind == DeviceKind.IosPhysical || kind == DeviceKind.MacCatalyst;
}
