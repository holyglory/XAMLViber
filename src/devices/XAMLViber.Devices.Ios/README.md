# XAMLViber.Devices.Ios

iOS bridge. Requires a Mac host. Wraps:

- `dotnet-ios` / `xcrun simctl` for simulator control, app install, and launch.
- `libimobiledevice` (`ideviceinfo`, `idevicedebug`, `idevicesyslog`) for physical devices.
- USB-muxd-based TCP tunneling (`iproxy` or equivalent) so the daemon can reach the runtime's loopback port on a physical device.

Deploying to a physical iOS device still requires a provisioning profile; the bridge does not mint certificates, it only uses ones already provisioned in Xcode.
