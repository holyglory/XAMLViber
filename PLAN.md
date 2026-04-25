# XAMLViber — Global Plan

This is the canonical project plan. Sub-agents doing implementation work read this file first to understand where their task sits in the roadmap and what "done" means for the phase they're working on.

---

## 1. Architectural principles (anchors for every decision)

1. **Agent-first, IDE-optional.** The daemon + MCP facade + CLI is the product. IDE extensions are clients. If an IDE can do something the MCP surface can't, the MCP surface has a gap — fix it there.
2. **.NET 10+ everywhere** in production code. `netstandard2.0` appears only on the runtime-side trio (`Protocol`, `Abstractions`, `Transport`, plus `Runtime.Core`/`Runtime.Diagnostics`) so the runtime can embed in older WPF debuggees. No other exceptions.
3. **Dependency flow is one-way.** `shared` ← `runtime`; `shared` ← `daemon` ← `mcp` ← `cli`/`clients`. `devices` hangs off `daemon`. Nothing in `shared` references anything else in the tree.
4. **Platform specifics stay at the edge.** Platform code lives only in `Runtime.Wpf`, `Runtime.Maui/Platforms/*`, `Devices.Android`, `Devices.Ios`, `Devices.Desktop`. Everything else is platform-agnostic.
5. **Token-file auth on loopback.** Default bind is loopback; tokens are minted per session and written to a well-known file clients read. Remote binding is explicit opt-in.

## 2. Architectural addition — dual debugger engines

We integrate **both** `netcoredbg` (MIT, redistributable) **and** `vsdbg` (Microsoft, not redistributable). The trick is licensing: XAMLViber never ships vsdbg. We ship netcoredbg. vsdbg is used only when the invoking IDE client (VS 2026 or the VS Code C# extension) supplies a path to its own legally-installed copy.

### 2.1 Shape

`XAMLViber.Daemon.DebugAdapter` grows an abstraction:

```
DebugAdapter/
├── IDebugEngine.cs                Launch/Attach/SetBreakpoint/Continue/Step/Evaluate/GetStack/GetLocals
├── DebugEngineRegistry.cs         enumerates available engines at session start
├── DebugEngineCapabilities.cs     per-engine feature flags (conditional BPs, EnC, visualizers, async stacks)
├── DebugSession.cs                engine-agnostic wrapper the MCP tools call into
├── DapClient.cs                   thin DAP client used by both engines
├── BreakpointManager.cs           engine-agnostic
└── Engines/
    ├── NetCoreDbgEngine.cs        ships with daemon; default for agent/headless use
    └── VsDbgEngine.cs             used only when StartSessionRequest supplies VsDbgBinaryPath
```

### 2.2 Selection policy

- Default engine: `netcoredbg`. Always available. Agent workflows use this.
- Opt-in engine: `vsdbg`. Selected when the client passes `vsdbgPath` in the session config or sets `DebugEngine = "vsdbg"`. If the path is missing or the binary is absent, the daemon refuses cleanly ("vsdbg not available in this session") rather than silently falling back.
- The daemon never downloads, installs, caches, or bundles vsdbg.

### 2.3 Why both

vsdbg has a stronger expression evaluator (async state machines, lambdas in closures), better source-server and Razor support, and matches the expectations of developers using VS/VS Code for the rest of their .NET work. netcoredbg is always-on, free of licensing constraints, and fine for the core "breakpoint + step + evaluate" loop that covers most agent needs.

### 2.4 Capability negotiation

`list_debug_engines` (MCP tool) returns the engines the current session can use and their capabilities. Clients pick. The MCP tools under `Mcp.Tools.Debug` remain the same — they delegate through `DebugSession` to whichever engine is active.

---

## 3. Risk-retiring order (why the milestones are sequenced this way)

Each milestone is sized to retire one specific risk. If the milestone ships and the risk isn't retired, the milestone hasn't shipped.

| M | Risk retired | Demo-able outcome |
|---|---|---|
| M0 | Scaffolding churn | Solution builds (empty). Conventions set. |
| M1 | "Can an agent drive a XAML app with no IDE at all?" | Agent clicks a button in a running WPF app, sees state change. |
| M2 | "Can the daemon replace VS's build/run/deploy story?" | Agent opens a .sln, runs a WPF head, attaches, stops — all via MCP. |
| M3 | "Does hot reload work end-to-end, cross-process?" | Agent edits XAML + C#, sees running app update within seconds. |
| M4 | "Does the runtime survive a second platform?" | SampleApp.Maui on Windows head, same MCP surface. |
| M5 | "Does the cross-device story (adb + port forward) hold?" | SampleApp.Maui on Android emulator, agent-driven. |
| M6 | "Does iOS work despite needing a Mac + signing?" | SampleApp.Maui on iOS Simulator. |
| M7 | "Do both debugger engines behave identically behind the abstraction?" | Agent sets a breakpoint, steps, evaluates — works with netcoredbg and vsdbg. |
| M8 | "Are IDE clients genuinely thin?" | VS Code extension shipped with zero logic duplication from the daemon. |
| M9 | "Do advanced diagnostics scale to real apps?" | Heap dump, CPU trace, binding-error stream on a non-toy app. |
| M10 | "Can we actually ship this to users?" | Single-file daemon + CLI binaries; NuGet packages; marketplace listings. |

Any milestone that stops retiring its named risk goes back to in-progress.

---

## 4. Milestones and phases

Phases inside a milestone are the delegation unit. One phase ≈ one sub-agent (sometimes a few sub-agents in parallel when the work is independent).

### M0 — Foundation *(scaffolding complete; finishing conventions)*

**M0.P1** Repo conventions — `.editorconfig`, `Directory.Packages.props` (central package management, `ManagePackageVersionsCentrally=true`), `Directory.Build.props` extensions for analyzers, `.gitattributes`. Per-project csprojs have their explicit `Version=` attributes stripped. *One sub-agent.*
**M0.P2** Orchestration toolkit — `ops/` folder with scripts the main context uses: `ops/integrate.sh <branch>` merges a sub-agent's branch into an integration branch; `ops/build.sh` runs solution-level build with structured output; `ops/test.sh` runs test projects with filter support; `ops/phase-status.sh` prints the manifest. Plus `ORCHESTRATION.md` — the live manifest tracking phase → worktree → branch → state. *One sub-agent.*
**M0.P3** Central `XAMLViber.sln` regeneration — replace the placeholder with a real sln that references all 27 csproj files, with solution folders mirroring the physical layout. *One sub-agent.*
**M0.P4** Contracts review — read every file in `src/shared/`, confirm interfaces cover the DTOs we'll need for M1 and M2, freeze v0.1 protocol. Write `src/shared/XAMLViber.Protocol/CHANGELOG.md` with the v0.1 contract baseline. *One sub-agent, Explore → Plan hand-off.*
**M0.P5** Local build baseline — `dotnet restore && dotnet build XAMLViber.sln` produces zero errors on Linux for all projects that are buildable there (everything except `Runtime.Wpf`, `Runtime.Maui`, `VSExtension`). Platform-restricted csprojs are marked with `<EnableDefaultCompileItems Condition="...">false</EnableDefaultCompileItems>` fallbacks so the solution restores cleanly even on hosts that can't build them. *One sub-agent.*

**Exit criterion:** Main context runs `ops/build.sh` locally; Linux-buildable projects succeed; platform-restricted projects cleanly skip (not fail). `ORCHESTRATION.md` is live and accurate.

### M1 — WPF Agent Loop *(vertical slice, no daemon, no hot reload)*

**M1.P1** Transport implementations — WebSocket client + server, named pipe client + server, framing, auth token. *One sub-agent, worktree.*
**M1.P2** Runtime.Core — `XamlViberRuntime`, `McpServerHost`, `ToolRegistry`, `TokenFile`, `ServiceCollectionExtensions`. *One sub-agent, depends on P1.*
**M1.P3** Runtime.Wpf adapters — `WpfAppHost`, `WpfVisualTreeInspector`, `WpfScreenshotProvider`, `WpfInputSimulator` (click + type + send_key only; swipe/long-press come later). *One sub-agent, worktree, depends on P2.*
**M1.P4** First five MCP tools — `screenshot`, `get_visual_tree`, `get_element`, `click`, `type`. *One sub-agent, depends on P3.*
**M1.P5** Direct-connect CLI — `xvib connect <endpoint>` plus the five tool subcommands. No daemon, just point at the WPF app's loopback endpoint. *One sub-agent, depends on P4.*
**M1.P6** SampleApp.Wpf — a real window with Button, TextBox, ListBox, and a broken binding. *One sub-agent, parallel with P1–P5.*
**M1.P7** E2E test — agent script hits `screenshot` → `click("Button[Name='Submit']")` → `screenshot` → diff. *One sub-agent (verification phase), depends on all prior.*

**Exit criterion:** An operator with only `xvib` and a Claude/Codex agent, no VS installed, can modify the button's Click handler, observe state, and iterate.

### M2 — Daemon Orchestration

**M2.P1** Daemon.BuildHost — `SolutionLoader`, `ProjectGraph`, `BuildRunner`, `DiagnosticsAggregator` via MSBuildWorkspace + `dotnet` CLI. *One sub-agent.*
**M2.P2** Daemon core — `DaemonHost`, `SessionManager`, `Session`, `ClientConnection`, `DeviceRegistry`. *One sub-agent, depends on P1.*
**M2.P3** Devices.Desktop — launcher, attach, process enumeration, stdout/stderr streaming. *One sub-agent, parallel with P1/P2.*
**M2.P4** Mcp.Facade — `McpFacadeServer`, `ToolForwarder`, `SessionRouter`, authentication. *One sub-agent, depends on P2.*
**M2.P5** Solution/Lifecycle/Inspection/Interaction tool set — `open_solution`, `list_projects`, `get_project_graph`, `get_diagnostics`, `run`, `stop`, `attach`, `restart`, `list_devices`, plus the Inspection/Interaction tools from M1 but session-scoped. *One or two sub-agents, depends on P4.*
**M2.P6** CLI daemon mode — `xvib daemon start/stop/status`, autostart on missing daemon. *One sub-agent, depends on P4.*
**M2.P7** E2E — agent script: `xvib open ./SampleApp.sln && xvib run --project SampleApp.Wpf && xvib click ... && xvib stop`. *Verification sub-agent.*

**Exit criterion:** Agent opens a solution, runs a project, interacts with it, stops it — daemon handles the whole lifecycle.

### M3 — Hot Reload

**M3.P1** Daemon.HotReload engine — `WatchedFileSet` (cross-platform debounced watcher), `XamlReloader` (no compile, just push the text), `CodeReloader` (Roslyn `EmitBaseline`/`EmitDifference`). *One sub-agent.*
**M3.P2** Runtime.Wpf.WpfHotReloadAdapter — apply XAML via `BamlReader`/`XamlReader.Parse`, apply metadata updates via `MetadataUpdateHandler`. *One sub-agent, depends on P1.*
**M3.P3** Xaml MCP tools — `read_file`, `write_file`, `apply_edit`, `hot_reload_status`. *One sub-agent, depends on P2.*
**M3.P4** E2E — agent edits `MainWindow.xaml`, change reflected in running app inside 3s; edits a C# method, same. *Verification sub-agent.*

**Exit criterion:** Edit → visible change, no restart, measured in seconds not minutes.

### M4 — MAUI Windows head

**M4.P1** Runtime.Maui shared adapters — `MauiAppHost`, `MauiVisualTreeInspector`, `MauiScreenshotProvider`, `MauiXamlSource`, `MauiInputSimulator` partials (shared side). *One sub-agent.*
**M4.P2** Windows platform folder — `MauiInputSimulator.Windows.cs` input injection via `Microsoft.UI.Input.InputInjector`, WinUI screenshot path. *One sub-agent, depends on P1.*
**M4.P3** SampleApp.Maui filled in — one page with varied controls, XAML hot reload wired. *One sub-agent, parallel.*
**M4.P4** MAUI Hot Reload adapter — `MauiHotReloadAdapter` plugging into MAUI's existing XAML HR pipeline. *One sub-agent, depends on P1.*
**M4.P5** E2E on Windows — agent drives MAUI-on-Windows same way it drove WPF. *Verification sub-agent.*

**Exit criterion:** All M1/M2/M3 capabilities work on MAUI-Windows.

### M5 — MAUI Android

**M5.P1** Devices.Android — `AdbClient`, `AndroidEmulatorManager`, `AndroidDeviceBridge`, port forwarding, APK install. *One sub-agent.*
**M5.P2** Android platform folder — `MauiInputSimulator.Android.cs` via `MotionEvent` + `View.dispatchTouchEvent`, native screenshot fallback. *One sub-agent, parallel with P1.*
**M5.P3** Transport adaptation — runtime listens on `0.0.0.0:<port>` inside the emulator; daemon connects via `adb forward tcp:<hostPort> tcp:<devicePort>`. Auth token still required. *One sub-agent, depends on P1.*
**M5.P4** Logcat streaming into `DiagnosticsCollector`. *One sub-agent.*
**M5.P5** E2E — SampleApp.Maui deployed to AVD, driven by agent over forwarded port. *Verification sub-agent.*

**Exit criterion:** Agent deploys MAUI app to a fresh Android emulator and interacts with it, zero manual steps.

### M6 — MAUI iOS

**M6.P1** Devices.Ios — `IosSimulatorManager` (`xcrun simctl` wrapper), `IosPhysicalDeviceClient` (libimobiledevice), `IosDeviceBridge`. *One sub-agent, Mac runner only.*
**M6.P2** iOS platform folder — `MauiInputSimulator.iOS.cs` simulator touch synthesis; physical device is read-only in v1. *One sub-agent.*
**M6.P3** Mac Catalyst platform folder — mirror iOS patterns. *One sub-agent.*
**M6.P4** iOS port tunneling via `usbmuxd`/`iproxy` for physical devices. *One sub-agent, depends on P1.*
**M6.P5** Provisioning/signing docs — not automated, documented escape hatch for users. *Research sub-agent.*
**M6.P6** E2E on iOS Simulator. *Verification sub-agent.*

**Exit criterion:** SampleApp.Maui runs on iOS Simulator, agent-driven.

### M7 — Debugger integration (both engines)

**M7.P1** IDebugEngine abstraction + DebugEngineRegistry + DebugSession + capabilities model. *One sub-agent.*
**M7.P2** NetCoreDbgEngine — DAP client, process spawn, binary location (ships with daemon), smoke test attaching to a WPF app. *One sub-agent, depends on P1.*
**M7.P3** VsDbgEngine — same DAP surface, accepts binary path from client, refuses if missing. Legal review of invocation path. *One sub-agent, depends on P1.*
**M7.P4** Debug MCP tools — `list_debug_engines`, `set_breakpoint`, `continue`, `step`, `evaluate`, `get_stack`, `get_locals`. *One sub-agent, depends on P2 + P3.*
**M7.P5** Cross-engine conformance test suite — same test cases run against both engines, results compared. Differences documented, not papered over. *Verification sub-agent.*

**Exit criterion:** Agent debugging a WPF app with netcoredbg behaves identically to an agent debugging the same app with vsdbg (modulo documented engine-specific capabilities).

### M8 — IDE Clients

**M8.P1** VS Code extension scaffolding — TypeScript, MCP client to daemon, DAP proxy to `Daemon.DebugAdapter` endpoint. *One sub-agent.*
**M8.P2** VS Code UI — tool window hosting visual tree inspector, element property panel, binding-error gutter decorators. *One sub-agent, depends on P1.*
**M8.P3** VS Code debugger glue — surface the daemon's DAP endpoint as a debug configuration; allow user to point at their vsdbg install. *One sub-agent, depends on P1 + M7.*
**M8.P4** VS 2026 VSIX scaffolding — VisualStudio.Extensibility SDK, out-of-proc `net10.0`. *One sub-agent.*
**M8.P5** VS 2026 parity with VS Code UI. *One sub-agent, depends on P4.*
**M8.P6** Rider plugin — deferred, not in v1. Create placeholder only.

**Exit criterion:** Users can install the VS Code extension, click "Start XAMLViber Session", and get parity with the CLI/agent experience.

### M9 — Advanced Diagnostics

**M9.P1** Runtime.Diagnostics full surface — `ExceptionListener`, `LoggerSink` as `ILoggerProvider`, `EventPipeBridge` (CPU trace, GC events, heap dump via `DiagnosticsClient`). *One sub-agent.*
**M9.P2** Diagnostics MCP tools — `tail_logs`, `get_binding_errors`, `get_exceptions`, `heap_dump`, `cpu_trace`. *One sub-agent, depends on P1.*
**M9.P3** Sample hardening — `SampleApp.Maui.Blazor` filled in and validated; larger sample with hybrid navigation to catch edge cases. *One sub-agent.*
**M9.P4** Perf baseline — benchmark visual tree serialization, input round-trip, hot reload apply; publish numbers in `docs/perf.md`. *One sub-agent.*

**Exit criterion:** Diagnostic tools actually help debug a real MAUI app (not just a demo), as judged by dogfooding.

### M10 — Release engineering

Since there's no CI, every publish step here is a reproducible script in `ops/release/` that the maintainer runs by hand. No release should require secret keys living anywhere but the maintainer's machine.

**M10.P1** Single-file publish scripts — `ops/release/publish-daemon.sh` and `ops/release/publish-cli.sh` for win-x64, osx-arm64, osx-x64, linux-x64. Output lands in `artifacts/` with checksums. *One sub-agent.*
**M10.P2** NuGet pack scripts — `ops/release/pack-nugets.sh` produces the seven runtime/protocol packages with correct version stamping and symbol packages. Signing left as a maintainer step (keys are personal). *One sub-agent.*
**M10.P3** VS Code extension packaging script — `ops/release/package-vscode.sh` uses `vsce package`. Publish is manual (`vsce publish` with personal PAT). *One sub-agent.*
**M10.P4** VS 2026 VSIX packaging — `ops/release/package-vsix.sh`. Publish manual. *One sub-agent.*
**M10.P5** Documentation site — Docusaurus or similar; tool reference auto-generated from `ToolDefinition` entries. Generator is a build-time tool, not a runtime service. *One sub-agent.*
**M10.P6** Opt-in telemetry + crash reporting (hard opt-in; no data without explicit consent). *One sub-agent.*
**M10.P7** v1.0 RC, bug bash, release checklist. *Orchestrated by main.*

**Exit criterion:** Maintainer on a fresh machine can clone the repo, run `ops/release/publish-all.sh`, end up with artifacts that are identical to the ones they'd publish.

---

## 5. Orchestration model — how sub-agents get delegated

The main conversation's job is **only** planning, delegation, integration, and review. It does not write production code.

There is no external CI. The main context is the CI — it pulls branches, assembles them into the integration tree, builds, tests, and feeds issues back to sub-agents.

### 5.1 Per-phase pattern

1. **Context pack.** Main builds a per-phase context pack: which contracts (from `src/shared/`) the phase must satisfy, which files it may modify, which it must not touch, prior-phase outputs it depends on, acceptance criteria, the exact `ops/` commands that will verify the work.
2. **Spawn.** Main spawns a sub-agent with `subagent_type: "general-purpose"`, `isolation: "worktree"` — this creates an isolated git worktree on a fresh branch. For research-heavy phases, `Explore` first, then `general-purpose`.
3. **Parallelize when safe.** Independent phases inside the same milestone ship as concurrent sub-agents in one message (multiple `Agent` tool calls in one turn). Phases that touch overlapping files or depend on each other serialize.
4. **Sub-agent returns a branch.** When `isolation: "worktree"` agents finish, they return the worktree path and branch name. Main records these in `ORCHESTRATION.md`.
5. **Integration.** Main runs `ops/integrate.sh <branch>` to merge the branch into the integration tree, then `ops/build.sh` and `ops/test.sh`. If Linux can't build the platform-specific piece (WPF, MAUI heads, VSIX), main verifies with structure/restore/analyzer checks and flags the gap for host-side verification.
6. **Review.** Main reads the diff with Grep/Read — never trusts the sub-agent's report alone. The report is a hint; the worktree is the truth.
7. **Feedback loop.** If the build breaks or behavior is wrong, main sends a follow-up message to the **same sub-agent** via `SendMessage` (continues with full context, branch still checked out) rather than spawning fresh. Only spawn fresh if the sub-agent has been released or the scope of the fix is substantively different.
8. **Accept or roll back.** On acceptance, main closes the worktree and leaves the branch merged. On rejection after N follow-ups, main rolls back the merge and re-delegates with a refined prompt.
9. **Milestone verification.** Every milestone's final phase is an independent verification pass by a different sub-agent that did not see the implementation agents' reasoning. It checks the exit criterion against the actual tree.

### 5.2 Sub-agent prompt skeleton

Every implementation sub-agent gets a prompt with this shape:

```
You are implementing XAMLViber phase <M#.P#>: <title>.

Read these files first (no exceptions):
- /.../PLAN.md  (this file — find M#.P# for full context)
- /.../src/shared/XAMLViber.Protocol/**  (wire contracts — do not modify)
- /.../src/shared/XAMLViber.Abstractions/**  (interfaces — do not modify)
- <phase-specific dependency files>

You are allowed to modify:
- <explicit file/folder allowlist>

You must not:
- Modify anything under src/shared/ — those are frozen contracts.
- Add new NuGet dependencies without justification.
- Invent new interfaces in src/shared/.

Deliverable: <exact acceptance criteria from PLAN.md>.
Verification: <exact test/command that must pass>.

Report in under 300 words: what you changed, what you did not change, what surprised you, any contracts that felt wrong.
```

### 5.3 What goes back to main

Each sub-agent report contains:
1. Files changed (the worktree diff is the authoritative answer — the report is a summary).
2. Tests added + pass/fail summary.
3. Anything the agent found surprising or load-bearing that future phases need to know.
4. Concrete contract issues to escalate (main decides whether to amend contracts or reject the work).

### 5.4 Parallelism policy

- Phases with no dependency arrow between them run concurrently.
- Phases that touch the same files run sequentially, period.
- Research sub-agents (Explore) can always run concurrently with implementation sub-agents as long as they don't write.

### 5.5 Context budgeting

The main conversation never loads the full diff of a sub-agent's work; it reads the worktree with targeted tools (Grep, specific file Reads). Sub-agent reports are capped at ~300 words. This keeps the main context available for orchestration, not swollen with implementation detail.

### 5.6 Platform-gated builds

Main runs on Linux. It can build: everything under `src/shared/`, `src/daemon/` (non-Windows specific bits), `src/mcp/`, `src/cli/`, `src/devices/XAMLViber.Devices.Android`, `src/devices/XAMLViber.Devices.Desktop`, and all tests that don't need a UI host. It **cannot** build: `Runtime.Wpf` (needs Windows), `Runtime.Maui` for any head (needs MAUI workload; iOS needs Mac), `VSExtension` (needs Windows + VS SDK), `Devices.Ios` runtime integration tests (needs Mac).

For each phase that produces platform-restricted artifacts, main does the checks it can (restore, analyzer, structural grep for contract violations, references to forbidden APIs) and emits a `docs/host-verification/M<#>-P<#>.md` stub listing exactly the commands the user needs to run on the matching host. Milestones M1, M4, M5, M6, and M8 all have at least one host-verification handoff in their exit gate.

### 5.7 ORCHESTRATION.md

Lives at the repo root alongside PLAN.md. Maintained by the main context. Structure:

```
# Active phases

| Phase | Sub-agent | Worktree | Branch | State | Notes |
|---|---|---|---|---|---|
| M0.P1 | #23 | /tmp/.../wt-m0-p1 | claude/m0-p1-conventions | integrated | |
| M0.P2 | #24 | /tmp/.../wt-m0-p2 | claude/m0-p2-orchestration | in-review | build fails — sent follow-up |
| ... |
```

Updated after every spawn, every integration attempt, every feedback cycle.

---

## 6. Acceptance gates between milestones

A milestone is not "done" until:

1. Its named risk has an executable demo that retires it.
2. All phases marked as verification in that milestone have passed.
3. A brief `docs/milestones/M#.md` captures what was built, what was deferred, and any new risks uncovered.
4. Main reviews the final state against the exit criterion — not the sub-agent's claim.

If any of those fail, the milestone goes back to in-progress and the relevant phases get re-delegated.

---

## 7. Out of scope for v1.0

So we don't scope-creep:

- Visual designer surface (drag-drop UI builder).
- Real-device iOS input injection (read-only is fine for v1).
- Profiling UIs (we expose the raw traces, not a flame-graph viewer).
- Cloud/remote daemon deployment (local only for v1).
- Rider plugin.
- Non-XAML cross-platform UIs (Blazor-only, Uno, Avalonia).

These land in v1.1+ once the core is stable.
