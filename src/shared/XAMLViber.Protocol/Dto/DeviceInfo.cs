namespace XAMLViber.Protocol.Dto;

public sealed record DeviceInfo(
    string Id,
    string DisplayName,
    DeviceKind Kind,
    string Platform,
    string? OsVersion,
    bool IsEmulator,
    bool IsConnected);

public enum DeviceKind
{
    DesktopWindows,
    DesktopMac,
    DesktopLinux,
    AndroidEmulator,
    AndroidPhysical,
    IosSimulator,
    IosPhysical,
    MacCatalyst,
}
