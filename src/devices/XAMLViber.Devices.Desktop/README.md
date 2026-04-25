# XAMLViber.Devices.Desktop

Desktop process control. Launches and attaches to WPF / MAUI-Windows / MAUI-MacCatalyst apps running on the local machine. Provides process discovery, kill, and stdout/stderr streaming.

No network tunneling needed here — the runtime's loopback endpoint is directly reachable from the daemon.
