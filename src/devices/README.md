# src/devices/

Platform bridges the daemon uses to reach devices and emulators. Each bridge implements `IDeviceBridge`. Nothing here depends on Visual Studio or any IDE.

| Project | Handles |
|---|---|
| `XAMLViber.Devices.Android` | `adb`, Android emulator lifecycle, port forwarding, app install. |
| `XAMLViber.Devices.Ios` | `dotnet-ios`, `idevice*` family (libimobiledevice), Simulator control. Mac-only. |
| `XAMLViber.Devices.Desktop` | Process launch and attach for Windows/macOS/Linux desktop apps. |
