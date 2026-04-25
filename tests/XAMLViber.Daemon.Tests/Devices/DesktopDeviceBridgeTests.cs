using System.Runtime.InteropServices;
using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Devices.Desktop;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Daemon.Tests.Devices;

public sealed class DesktopDeviceBridgeTests
{
    [Fact]
    public void SupportedKind_Matches_Platform()
    {
        var launcher = new DesktopProcessLauncher();
        var bridge = new DesktopDeviceBridge(launcher);

        var expectedKind = GetCurrentPlatformKind();
        Assert.Equal(expectedKind, bridge.SupportedKind);
    }

    [Fact]
    public async Task ListDevices_Returns_Local_Machine()
    {
        var launcher = new DesktopProcessLauncher();
        var bridge = new DesktopDeviceBridge(launcher);

        var devices = await bridge.ListDevicesAsync();

        Assert.NotNull(devices);
        Assert.Single(devices);

        var device = devices[0];
        Assert.Equal(Environment.MachineName, device.Id);
        Assert.Contains(Environment.MachineName, device.DisplayName);
        Assert.False(device.IsEmulator);
        Assert.True(device.IsConnected);
        Assert.Equal(GetCurrentPlatformKind(), device.Kind);
        Assert.NotNull(device.Platform);
        Assert.NotNull(device.OsVersion);
    }

    [Fact]
    public async Task StartEmulator_Throws_NotSupported()
    {
        var launcher = new DesktopProcessLauncher();
        var bridge = new DesktopDeviceBridge(launcher);

        var ex = await Assert.ThrowsAsync<NotSupportedException>(
            () => bridge.StartEmulatorAsync("someprofile"));

        Assert.Contains("emulator", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeployAsync_Throws_NotSupported()
    {
        var launcher = new DesktopProcessLauncher();
        var bridge = new DesktopDeviceBridge(launcher);

        var request = new DeployRequest("/path/to/project", "Debug", "net10.0", null);
        var ex = await Assert.ThrowsAsync<NotSupportedException>(
            () => bridge.DeployAsync("local", request));

        Assert.Contains("BuildHost", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ForwardPortAsync_Throws_NotSupported()
    {
        var launcher = new DesktopProcessLauncher();
        var bridge = new DesktopDeviceBridge(launcher);

        var ex = await Assert.ThrowsAsync<NotSupportedException>(
            () => bridge.ForwardPortAsync("local", 5000));

        Assert.Contains("forward", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InstallAsync_Throws_NotSupported()
    {
        var launcher = new DesktopProcessLauncher();
        var bridge = new DesktopDeviceBridge(launcher);

        var ex = await Assert.ThrowsAsync<NotSupportedException>(
            () => bridge.InstallAsync("local", "/path/to/package"));

        Assert.Contains("install", ex.Message, StringComparison.OrdinalIgnoreCase);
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
