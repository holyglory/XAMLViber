# Remaining host-gated work

Everything in `src/` that the Linux sandbox can compile is **done and green** (22 projects passing, 7 platform-restricted projects cleanly skipped, 180+ tests passing across the test projects). The following milestones have phases that need a Windows or Mac host to finish.

## M1.P3 / M1.P6 / M1.P7 — WPF (Windows)

See `docs/host-verification/M1-windows.md`.

- **M1.P3** Fill `src/runtime/XAMLViber.Runtime.Wpf/` implementations against the scaffolded shapes. `WpfAppHost`, `WpfVisualTreeInspector`, `WpfInputSimulator` (click/type/send_key minimum; swipe/long-press deferred to platform-specific future phase), `WpfScreenshotProvider`, `WpfXamlSource`, `WpfHotReloadAdapter`. Add `WpfToolProvider : IToolProvider` that registers the five M1 MCP tools with the WPF-specific platform adapters from DI.
- **M1.P6** Fill `samples/SampleApp.Wpf/`: `MainWindow.xaml` with representative controls plus a deliberately broken binding for diagnostics demo; `App.xaml.cs` wires `AddXAMLViberDebugServer().AddXAMLViberWpf()`.
- **M1.P7** E2E: agent-driven screenshot → click → type → screenshot, verifying the M1 thesis (agent drives WPF without VS).

Also re-enable 6 Transport integration tests currently `[Fact(Skip=...)]` on Linux — they pass on Windows.

## M3.P2 / M3.P4 — WPF Hot Reload (Windows)

- **M3.P2** `WpfHotReloadAdapter` — implement `ApplyXamlAsync` (re-parse via `XamlReader.Parse`, swap visual tree) and `ApplyMetadataUpdateAsync` (receive Roslyn deltas, apply via `MetadataUpdateHandler`).
- **M3.P4** E2E: edit `MainWindow.xaml` or a `.cs`, observe live update without restart. `HotReloadEngine` watches files; this exit criterion fires on successful apply via the `Applied` event.

Also: return to `CodeReloader` in `src/daemon/XAMLViber.Daemon.HotReload/` and implement real Roslyn `EmitBaseline`/`EmitDifference` delta production. Currently it's a stub that no-ops when no baseline exists.

## M4 — MAUI Windows head (Windows, with MAUI workloads)

- **M4.P1** Fill `src/runtime/XAMLViber.Runtime.Maui/Shared/` against the scaffolded shapes.
- **M4.P2** Fill `Platforms/Windows/MauiInputSimulator.Windows.cs` — native touch/input injection via `Microsoft.UI.Input.InputInjector`; platform-specific screenshot path.
- **M4.P3** Fill `samples/SampleApp.Maui/` targeting the Windows head. `MauiProgram.CreateMauiApp().UseXAMLViber()`.
- **M4.P4** `MauiHotReloadAdapter` — MAUI XAML Hot Reload pipeline integration.
- **M4.P5** E2E on Windows MAUI — same five-tool agent loop as M1.P7.

## M5 — MAUI Android (Linux/Mac/Windows with Android SDK + emulator)

`src/devices/XAMLViber.Devices.Android/` is already Linux-buildable; what's gated is:

- **M5.P2** `Platforms/Android/MauiInputSimulator.Android.cs` native `MotionEvent`/`View.dispatchTouchEvent` implementation. Needs `net10.0-android` workload.
- **M5.P3** `adb forward tcp:<hostPort> tcp:<devicePort>` tunneling so the daemon connects to the in-emulator runtime port. The `AdbClient.ForwardAsync` is scaffolded; add an integration test that actually runs on a live emulator.
- **M5.P5** E2E: deploy `SampleApp.Maui` to AVD, drive via `xvib` through forwarded port.

## M6 — MAUI iOS (Mac only; requires Xcode + provisioning)

- **M6.P1** `src/devices/XAMLViber.Devices.Ios/` implementations (currently skeleton). Wraps `xcrun simctl` + `libimobiledevice`.
- **M6.P2** `Platforms/iOS/MauiInputSimulator.iOS.cs` — `UITouch` synthesis (simulator only; physical devices reject synthetic touches outside UI tests).
- **M6.P3** Mac Catalyst parity.
- **M6.P4** USB tunneling via `usbmuxd`/`iproxy` for physical devices.
- **M6.P5** Provisioning/signing docs (not automated; the user must have Xcode-provisioned profiles).
- **M6.P6** E2E on iOS Simulator.

## M8 — IDE clients

### VS Code (Linux/Mac/Windows; TypeScript + Node)

- **M8.P1/P2** Fill `src/clients/XAMLViber.VSCode/`: TypeScript extension that connects to the daemon's facade via MCP and surfaces the visual tree inspector, element property panel, binding-error gutter. Compile with `tsc`, package with `vsce package`.
- **M8.P3** DAP bridge: expose the daemon's `Daemon.DebugAdapter` endpoint as a debug configuration type `"xamlviber"`.

### VS 2026 VSIX (Windows)

- **M8.P4** Fill `src/clients/XAMLViber.VSExtension/` against the VisualStudio.Extensibility SDK (out-of-proc, net10.0 extension model). Tool windows, gutter markers, debugger integration.
- **M8.P5** Parity with the VS Code UI.

## Also carried as tech debt

- **System.CommandLine 2.0 migration** for the CLI (currently string-switch dispatch; migrate when a stable SCL ships).
- **NuGetAudit=false** in `Directory.Build.props` — re-enable when the package set stabilizes.
- **`CodeReloader` first-baseline handling** — emits deltas only when an EmitBaseline has been captured from a prior build. Wire up the capture step during the first full build triggered by `open_solution`.
- **Dynamic tool discovery** in `ToolForwarder` — currently hardcodes the session-scoped tool name set. Query from the connected session's `IMcpClient.ListToolsAsync()` when available.

## What's on Linux, done

- All 11 milestones' Linux-buildable portions: M0, M1 (Transport/Core/tools/CLI), M2 (full), M3 (engine + tools), M7 (full abstraction + both engines), M9 (full), M10 (full).
- 22 projects build, 7 platform-restricted projects cleanly skip.
- Test suites green: Transport (12/0/6), Mcp.Tools (61/2/0), Daemon (65/3/0), Daemon.IntegrationTests (5/0/0), Protocol (0/0/0 — unit tests are stubs).
- `ops/e2e-m2.sh` validates daemon-lifecycle end-to-end on Linux without platform adapters.
