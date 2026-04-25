using Moq;
using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Daemon.HotReload;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Daemon.Tests.HotReload;

public sealed class XamlReloaderTests
{
    [Fact]
    public async Task ApplyAsync_Calls_Session_HotReload()
    {
        // Arrange
        var reloader = new XamlReloader();
        var mockHotReload = new Mock<IHotReloadClient>();
        var mockSession = new Mock<ISession>();
        var device = new DeviceInfo("test-device", "Test Device", DeviceKind.DesktopWindows, "Windows", "10.0", false, true);

        mockSession.Setup(s => s.HotReload).Returns(mockHotReload.Object);
        mockSession.Setup(s => s.Info).Returns(new SessionInfo(
            "test-session",
            "TestProject",
            "net10.0",
            device,
            SessionState.Running,
            DateTimeOffset.UtcNow
        ));

        var documentUri = "file:///MainWindow.xaml";
        var xaml = "<Window />";

        // Act
        await reloader.ApplyAsync(documentUri, xaml, mockSession.Object);

        // Assert
        mockHotReload.Verify(
            h => h.ApplyXamlAsync(documentUri, xaml, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task ApplyAsync_Catches_NotSupportedException()
    {
        // Arrange
        var reloader = new XamlReloader();
        var mockHotReload = new Mock<IHotReloadClient>();
        var mockSession = new Mock<ISession>();
        var device = new DeviceInfo("test-device", "Test Device", DeviceKind.DesktopWindows, "Windows", "10.0", false, true);

        mockHotReload
            .Setup(h => h.ApplyXamlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotSupportedException("XAML hot reload not supported"));

        mockSession.Setup(s => s.HotReload).Returns(mockHotReload.Object);
        mockSession.Setup(s => s.Info).Returns(new SessionInfo(
            "test-session",
            "TestProject",
            "net10.0",
            device,
            SessionState.Running,
            DateTimeOffset.UtcNow
        ));

        // Act & Assert - should not throw
        await reloader.ApplyAsync("file:///test.xaml", "<Window />", mockSession.Object);
    }
}
