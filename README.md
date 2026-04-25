# XAMLViber

**Vibecoding and debugging toolchain for .NET XAML apps (WPF and MAUI), driven by AI agents through MCP — no Visual Studio required.**

XAMLViber lets a coding agent (Claude, Codex, anything that speaks MCP) write, run, inspect, and debug your WPF or MAUI app the way a human would: take a screenshot, see the visual tree, click a button, type into a TextBox, observe binding errors, hot-reload a XAML edit, set a breakpoint. All from a CLI or an MCP connection. No IDE in the loop.

```
┌─────────────┐   MCP    ┌─────────────────┐   MCP    ┌──────────────────┐
│  agent /    │ ───────▶ │  daemon         │ ───────▶ │  your app        │
│  xvib CLI   │          │  (orchestrator) │          │  (WPF / MAUI)    │
│  / VS Code  │          │  + facade + HR  │          │  + runtime lib   │
└─────────────┘          │  + debug engine │          └──────────────────┘
                         └─────────────────┘
```

---

## Quick start

### 1. Install prerequisites

- **.NET 10 SDK** (`dotnet --version` ≥ 10.0.200). Get it from <https://dot.net>.
- **Optional, for MAUI**: `dotnet workload install maui`.
- **Optional, for breakpoint debugging**: a copy of [`netcoredbg`](https://github.com/Samsung/netcoredbg) on `PATH`, or set `NETCOREDBG_PATH`.

### 2. Clone and build

```bash
git clone https://github.com/holyglory/XAMLViber.git
cd XAMLViber
dotnet build XAMLViber.sln
```

### 3. Add the runtime to your XAML app

For a **WPF** app, install the runtime NuGet packages (or reference the projects directly while local), then in `App.xaml.cs`:

```csharp
using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Runtime;
using XAMLViber.Runtime.Wpf;
using XAMLViber.Mcp.Tools;

protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);

    var services = new ServiceCollection();
    services.AddXAMLViberDebugServer();   // host the MCP server
    services.AddXAMLViberWpf();           // wire WPF visual tree, input, screenshots
    services.AddXAMLViberRuntimeTools();  // register the 5 in-process tools

    var provider = services.BuildServiceProvider();
    provider.GetRequiredService<XamlViberRuntime>()
            .StartAsync().GetAwaiter().GetResult();

    new MainWindow().Show();
}
```

For **MAUI** (any head):

```csharp
public static MauiApp CreateMauiApp() =>
    MauiApp.CreateBuilder()
        .UseMauiApp<App>()
        .UseXAMLViber()   // extension method from XAMLViber.Runtime.Maui
        .Build();
```

When the app starts, it binds an MCP WebSocket on a random loopback port and writes a discovery file at `%LocalAppData%/XAMLViber/session-<pid>.json` containing the endpoint and an auth token.

### 4. Drive it from the CLI

In another terminal:

```bash
# Build the CLI once
dotnet build src/cli/XAMLViber.Cli/XAMLViber.Cli.csproj
alias xvib='dotnet run --project src/cli/XAMLViber.Cli/XAMLViber.Cli.csproj --'

# Inspect
xvib tree --depth 3                        # JSON visual tree
xvib element <id>                          # one element + properties
xvib screenshot --out before.png           # PNG of the window

# Interact
xvib click "<element-id>"                  # left-click
xvib click "<id>" --button right           # right-click
xvib click "<id>" --double                 # double-click
xvib type "<textbox-id>" "hello world"
xvib type "<id>" "fresh value" --clear-first

# Re-screenshot to see the effect
xvib screenshot --out after.png
```

The CLI auto-discovers your running app via the session token file. Pass `--endpoint <ws://…> --token <…>` to override.

---

## The daemon — multi-app orchestration

The runtime above is enough for a single app talking to a single agent. For **build/run/deploy**, **hot reload**, and **multi-app sessions**, run the daemon:

```bash
xvib daemon start          # spawns the daemon, writes facade-*.json
xvib daemon status         # shows it's running, prints endpoint
xvib open ./MySolution.sln # daemon loads the solution
xvib projects              # list projects
xvib run --project ./src/MyApp/MyApp.csproj
xvib devices               # list available devices/emulators
xvib daemon stop
```

When the daemon is running, every tool command (`screenshot`, `click`, etc.) routes through the daemon facade instead of direct-connecting, so a single agent can manage multiple sessions at once.

---

## Connect from an AI agent (MCP)

Any MCP-speaking client can connect to the daemon's facade or directly to the runtime. The daemon facade endpoint and token are written to `%LocalAppData%/XAMLViber/facade-*.json`. For Claude Desktop, add to `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "xamlviber": {
      "command": "xvib",
      "args": ["mcp-stdio"]
    }
  }
}
```

(The `mcp-stdio` transport mode bridges stdio to the daemon's WebSocket — see `docs/tools/README.md` for the full tool list and `docs/telemetry.md` for the privacy posture.)

---

## VS Code extension

```bash
cd src/clients/XAMLViber.VSCode
npm ci
npm run package
code --install-extension xamlviber-vscode-0.1.0.vsix
```

The extension auto-discovers the daemon, surfaces the visual tree in a sidebar, and registers a `xamlviber` debug configuration that bridges to the daemon's debug adapter (netcoredbg by default; pass `vsdbgPath` in `launch.json` to use vsdbg from your VS Code C# extension install).

---

## Visual Studio 2026 extension

The VSIX in `src/clients/XAMLViber.VSExtension/` builds against the VisualStudio.Extensibility SDK and installs into VS 2026. Build on Windows:

```pwsh
dotnet build src\clients\XAMLViber.VSExtension\XAMLViber.VSExtension.csproj -c Release
```

The resulting `.vsix` lands in `bin/Release/`. Double-click to install, then **View → Other Windows → XAMLViber Visual Tree**.

---

## Debugger integration — both engines, your choice

XAMLViber speaks the Debug Adapter Protocol behind a single `IDebugEngine` abstraction. Two engines plug in:

| Engine | License | Bundled? | Strengths |
|---|---|---|---|
| **netcoredbg** | MIT | yes (drop the binary on `PATH`) | Default; works everywhere; covers breakpoints, stepping, evaluate, locals, stacks. |
| **vsdbg** | Microsoft | no — you point us at your existing copy | Stronger expression evaluator (async stacks, lambdas), Edit-and-Continue support. |

**XAMLViber never ships, downloads, or caches `vsdbg`** — that would violate Microsoft's license. To use it, supply a path from your VS or VS Code C# extension install:

```bash
xvib debug attach --pid <pid> --engine vsdbg --vsdbg-path "/path/to/vsdbg"
xvib debug breakpoint MainWindow.xaml.cs 42
xvib debug continue
xvib debug evaluate "viewModel.Items.Count"
xvib debug stack
```

Capability differences between engines are exposed via `xvib debug list-engines`.

---

## What works on what

| | Linux | Windows | macOS |
|---|---|---|---|
| Build the daemon, CLI, shared libs | ✅ | ✅ | ✅ |
| Run the daemon | ✅ | ✅ | ✅ |
| WPF runtime + sample app | build only | ✅ | — |
| MAUI runtime (Windows head) | build only | ✅ | — |
| MAUI runtime (Android) | with workload | with workload | with workload |
| MAUI runtime (iOS / Mac Catalyst) | — | — | ✅ |
| VS Code extension | ✅ | ✅ | ✅ |
| VS 2026 VSIX | build only | ✅ | — |

Linux can cross-compile Windows-targeted projects (`EnableWindowsTargeting=true` is on by default in `ops/build.sh`); the resulting DLLs run only on Windows.

---

## Repository layout

```
src/
  shared/           Protocol, Abstractions, Transport (incl. McpClient) — wire types + transport
  runtime/          Embedded in your app: Core, Wpf, Maui, Diagnostics
  daemon/           Long-running orchestrator: Daemon, BuildHost, HotReload, DebugAdapter
  devices/          Device bridges: Desktop, Android, Ios
  mcp/              Mcp.Facade (agent-facing endpoint), Mcp.Tools (~35 tools)
  cli/              xvib — the command-line driver
  clients/          VSCode (TypeScript), VSExtension (VS 2026), Rider (planned)
samples/
  SampleApp.Wpf, SampleApp.Maui, SampleApp.Maui.Blazor
tests/              one test project per major component
docs/               tool reference, telemetry policy, host-verification, release checklist
ops/                build/test/release scripts
```

---

## MCP tool reference

The MCP surface exposes ~35 tools across these categories:

- **Inspection**: `screenshot`, `get_visual_tree`, `get_element`, `get_properties`, `query_xaml`
- **Interaction**: `click`, `type`, `swipe`, `scroll`, `send_key`, `wait_for`
- **Solution**: `open_solution`, `list_projects`, `get_project_graph`, `get_diagnostics`
- **Lifecycle**: `run`, `stop`, `restart`, `attach`, `deploy_to_device`, `list_devices`
- **XAML editing**: `read_file`, `write_file`, `apply_edit`, `hot_reload_status`
- **Diagnostics**: `tail_logs`, `get_binding_errors`, `get_exceptions`, `heap_dump`, `cpu_trace`
- **Debug**: `list_debug_engines`, `set_breakpoint`, `continue`, `step`, `evaluate`, `get_stack`, `get_locals`

Full schemas in `docs/tools/`.

---

## Building from source

```bash
git clone https://github.com/holyglory/XAMLViber.git
cd XAMLViber
ops/build.sh                       # builds everything (cross-platform-aware)
ops/test.sh                        # runs the test suites
ops/e2e-m2.sh                      # daemon smoke test
```

`ops/release/` holds the publishing scripts (single-file `xvib`, daemon binaries per RID, NuGet pack, VSIX pack, VS Code extension pack).

---

## Configuration & security

- **Loopback by default.** The runtime and daemon bind to `127.0.0.1` on a random port. Remote binding requires explicit opt-in via `XamlViberOptions.AllowRemoteBinding = true`.
- **Token auth.** Each session mints a 256-bit token written to a 0600 file under `%LocalAppData%/XAMLViber/`. Clients pass it as `Authorization: Bearer <token>`.
- **Telemetry.** Hard opt-in only. See `docs/telemetry.md` for the full policy.

---

## Status

v0.1 alpha. Foundation, daemon, hot reload (XAML), debugger abstraction, diagnostics, and IDE clients are implemented. MAUI Android/iOS heads need their respective workloads installed; iOS additionally requires a Mac. Code-level hot reload (Roslyn `EmitDifference`) is stubbed pending v0.2.

See `PLAN.md` for the full roadmap, `ORCHESTRATION.md` for current per-milestone state, and `docs/host-verification/REMAINING.md` for what's left to verify on each platform.

---

## Contributing

Issues and PRs welcome. Conventions: `.editorconfig` is enforced, analyzers run as errors, Central Package Management (`Directory.Packages.props`) is the single source of truth for versions. See `PLAN.md` §5 for the orchestration model used to develop this codebase (sub-agents working in isolation, main context as integration layer).

## License

[MIT](./LICENSE) — copyright (c) 2026 holyglory.
