# src/daemon/

The long-running orchestrator. One daemon per user, started on demand (tray app, systemd user service, launchd agent). Clients — the MCP facade, `xvib`, IDE extensions — all talk to it over the same transport.

Replaces every capability a developer would otherwise get from Visual Studio: solution/project awareness, build, run, deploy, hot reload, and debug adapter orchestration.

| Project | Role |
|---|---|
| `XAMLViber.Daemon` | Host process, session registry, DI composition root, client accept loop. |
| `XAMLViber.Daemon.HotReload` | Watches source files, produces metadata deltas, pushes to runtime via session. |
| `XAMLViber.Daemon.BuildHost` | MSBuild workspace, `dotnet build`/`run`/`publish` wrappers, diagnostics surface. |
| `XAMLViber.Daemon.DebugAdapter` | Optional DAP bridge fronted by `netcoredbg` for breakpoint-style debugging. |

All projects target `net10.0`. The daemon has no dependency on Visual Studio, MSBuild-in-VS, or any IDE.
