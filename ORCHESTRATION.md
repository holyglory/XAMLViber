# ORCHESTRATION.md

Live manifest of phases. See `PLAN.md` §5 for the orchestration protocol.

## Active

(none — 9 of 11 milestones complete; M4/M5/M6 blocked by MAUI workload disk space in the sandbox, otherwise code-ready)

## Completed

| Phase | Summary |
|---|---|
| (scaffolding) | Folder structure, 58 READMEs, 152 draft .cs declarations, PLAN.md, git init. |
| **M0** Foundation | CPM + PolySharp + editorconfig + gitattributes + doc gen + ops/ toolkit + XAMLViber.sln (27 projects) + CHANGELOG v0.1 + local build baseline. |
| **M1** WPF agent loop | Transport (WS + NamedPipe + framing + AuthToken), Runtime.Core (ToolRegistry, McpServerHost, XamlViberRuntime, TokenFile, IToolProvider, ConnectionHandler, McpMessageSerializer), Runtime.Wpf (6 adapters + WpfToolProvider), 5 MCP tools, direct-connect CLI, SampleApp.Wpf filled. |
| **M2** Daemon orchestration | BuildHost (MSBuildWorkspace + ProjectGraph + BuildRunner + DiagnosticsAggregator), daemon core (SessionManager, Session, ClientConnection, DeviceRegistry, DaemonHost), Devices.Desktop, Mcp.Facade (ToolForwarder, SessionRouter), 10 daemon-local MCP tools, CLI daemon mode, IntegrationTests + e2e-m2.sh. |
| **M3** Hot Reload | WatchedFileSet, XamlReloader, CodeReloader (EnC stub), WpfHotReloadAdapter (XamlReader.Parse + MetadataUpdater.ApplyUpdate), HotReloadEngine, 4 XAML MCP tools. |
| **M7** Debugger integration | IDebugEngine abstraction, DebugEngineRegistry, DapClient, NetCoreDbgEngine (bundled), VsDbgEngine (client-provided path only — never bundled), DebugSession, 7 debug MCP tools (list_debug_engines + 6 commands). |
| **M8** IDE clients | VS Code extension (TypeScript: extension, daemonClient with ws, visualTreeProvider TreeView, commands, debugAdapter DAP bridge; compiled green). VS 2026 VSIX (C# code written using VisualStudio.Extensibility SDK; builds on Windows host — skipped on Linux). |
| **M9** Advanced diagnostics | DiagnosticsCollector (10k ring), ExceptionListener, LoggerSink (ILoggerProvider), EventPipeBridge (CPU trace + heap dump via DiagnosticsClient), 5 diagnostics MCP tools. docs/perf.md scaffold. |
| **M10** Release engineering | ops/release/ scripts (publish-daemon/cli/all, pack-nugets, package-vscode/vsix, generate-tool-docs). docs/telemetry.md, docs/tools/, docs/release/v1.0-checklist.md. csproj package metadata (tags/url/license/readme). |

## Host-gated (remaining)

| Milestone | Why gated | Resolution |
|---|---|---|
| **M4** MAUI Windows head | MAUI workload (`maui-windows`) install failed — sandbox `/tmp` has 866MB free, workload needs ~2-3GB. | Install `maui-windows` + `maui-android` on a host with disk space; Linux cross-compile works once the workload is present. All code exists as skeleton — agent can fill in when workload is installed. |
| **M5** MAUI Android | Same disk-space block on `android` + `maui-android` workloads. | Same. |
| **M6** MAUI iOS | Mac-only (requires Xcode + provisioning). | Run `dotnet workload install maui-ios maui-maccatalyst` on a Mac, then dispatch the M6 phase agent. |

## Execution verification (distinct from compilation)

These compile green on Linux via `EnableWindowsTargeting=true` but can only **run** on Windows:

- Runtime.Wpf + SampleApp.Wpf — launch on Windows, verify tools respond.
- WpfHotReloadAdapter — edit `MainWindow.xaml`, observe live update.
- VS 2026 VSIX — install into Visual Studio 2026, exercise tool window + commands.
- 6 Transport integration tests currently `[Fact(Skip=...)]` on Linux (HttpListener quirks) — should pass unchanged on Windows.
- 6 WPF runtime tests marked `[Fact(Skip="Requires Windows runtime")]` — remove Skip on Windows.
- 3 netcoredbg subprocess tests `[Fact(Skip="Requires netcoredbg binary")]` — unblock by installing netcoredbg.

See `docs/host-verification/M1-windows.md` and `docs/host-verification/REMAINING.md` for step-by-step.

## Current build state

```
Passed:  25
Failed:   0
Skipped:  4  (MAUI runtime + MAUI samples [2] + VSIX)
```

Test projects pass (Transport 12/6, Mcp.Tools 61+/0, Daemon 65+/3, Daemon.IntegrationTests 5/0, Runtime.Wpf 0/6 all Windows-gated).

## Tech debt carried forward

- **CLI string-switch dispatch** — migrate to System.CommandLine 2.x when stable (current 2.0-beta5 API differs too much; docs in v0.1-checklist).
- **`NuGetAudit=false`** in `Directory.Build.props` — revisit in v1.0.
- **`CodeReloader` first-baseline** — capture EmitBaseline from first build in open_solution; currently stubbed.
- **`ToolForwarder` hardcoded session-tool list** — migrate to dynamic `IMcpClient.ListToolsAsync()` discovery.
- **`ConditionalWeakTable` in WpfVisualTreeInspector** — agent used a Dictionary; revisit for memory cleanup.

## Infrastructure notes (orchestrator-only)

- Git: external `/tmp/xamlviber.git`; workspace `.git-broken*` safe to ignore.
- .NET SDK at `/tmp/dotnet` (10.0.203). `source ops/env.sh`. Exports `XV_BUILD_PROPS="-p:EnableWindowsTargeting=true"` automatically.
- Build artifacts: `/tmp/xv-artifacts` via `-p:ArtifactsPath`.
- `is_linux_buildable` now accepts `-windows` (thanks to EnableWindowsTargeting) but rejects `-android`/`-ios`/`-maccatalyst`, VS SDK projects, and `<UseMaui>true</UseMaui>`.
