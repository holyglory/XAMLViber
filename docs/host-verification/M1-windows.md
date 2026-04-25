# M1 Windows Host Verification

Phases M1.P3 (Runtime.Wpf), M1.P6 (SampleApp.Wpf), M1.P7 (E2E demo) cannot be built or verified on the Linux sandbox — they need `net10.0-windows` + WPF. This doc lists the exact steps to exercise them on a Windows machine, closing the M1 exit gate.

## Prerequisites

- Windows 10 or 11.
- .NET 10 SDK (`dotnet --version` ≥ 10.0.203).
- Clone this repo to a path **outside** the virtiofs mount (the in-mount copy has orphaned `.git-broken*` directories).

## Step 1 — Run M1.P3 (Runtime.Wpf implementation)

The agent that drafted `src/runtime/XAMLViber.Runtime.Wpf/` implementations has not yet been dispatched — this phase is gated behind "runs on Windows." On a Windows machine, spawn the M1.P3 agent with the prompt in `docs/host-verification/M1-P3-prompt.md` (see below) or equivalent. The agent:

1. Fills `WpfAppHost`, `WpfVisualTreeInspector`, `WpfInputSimulator` (click, type, send_key — swipe/long-press deferred), `WpfScreenshotProvider`, `WpfXamlSource` — against the scaffolded shapes.
2. Adds `WpfToolProvider : IToolProvider` to register the Runtime.Wpf platform adapters into DI so the five M1 tools from M1.P4 find their dependencies.
3. Extends the `UseXAMLViberWpf()` extension method to wire everything up.

Expected commands:

```pwsh
cd <repo-root>
.\ops\build.ps1          # or ops/build.sh under WSL/git-bash
```

Projects added to the "Passed" bucket compared to the Linux build:
- `src/runtime/XAMLViber.Runtime.Wpf/XAMLViber.Runtime.Wpf.csproj`
- `tests/XAMLViber.Runtime.Wpf.Tests/XAMLViber.Runtime.Wpf.Tests.csproj`

## Step 2 — Run M1.P6 (SampleApp.Wpf fill-in)

The agent implements `samples/SampleApp.Wpf/`:
- `MainWindow.xaml` with ≥ 5 representative controls: `Button`, `TextBox`, `ListBox` bound to an `ObservableCollection<string>`, `ComboBox`, plus a deliberately-broken binding (e.g. `Path=DoesNotExist` on a TextBlock) for future diagnostics demos.
- `App.xaml.cs` calls `serviceCollection.AddXAMLViberDebugServer().AddXAMLViberWpf()`, builds the host, resolves `XamlViberRuntime`, calls `StartAsync()`.
- The token file lands at the default path; `xvib` can discover it.

## Step 3 — Run the M1.P7 E2E demo (M1 exit gate)

Open two terminals.

**Terminal 1 (the app):**
```pwsh
dotnet run --project samples\SampleApp.Wpf\SampleApp.Wpf.csproj
```
The window appears; token file written to `%LocalAppData%\XAMLViber\session-<pid>.json`.

**Terminal 2 (the agent/operator):**
```pwsh
$xvib = "dotnet run --project src\cli\XAMLViber.Cli\XAMLViber.Cli.csproj --"

# 1. Screenshot the initial state
& $xvib screenshot --out before.png

# 2. Dump the visual tree
& $xvib tree --depth 3

# 3. Find the Submit button's ID (read the JSON from step 2)
# 4. Click it
& $xvib click "<submit-button-id>"

# 5. Screenshot the new state
& $xvib screenshot --out after.png
```

Acceptance:
- `before.png` and `after.png` are valid PNG files, differ visibly (the click had an effect).
- `tree --depth 3` prints readable JSON with `VisualTreeNode`s.
- `type` works on the `TextBox`: `& $xvib type <textbox-id> "hello world"` changes the text.
- Return codes: every successful call returns 0; missing session / bad args return non-zero with a clear message.

If all of the above hold, **M1 is complete**. Post the PNGs and the tree JSON as artifacts for the M1 wrap-up commit.

## Known skipped-test backlog

Six transport integration tests from M1.P1 are `[Fact(Skip=...)]` on Linux because HttpListener / Named Pipes don't behave uniformly in the sandbox. On Windows, remove the Skip attributes and re-run:

```pwsh
dotnet test tests\XAMLViber.Transport.Tests\XAMLViber.Transport.Tests.csproj -c Debug --logger "console;verbosity=minimal"
```

All 18 tests should pass.

## Reporting back

When M1.P3/P6/P7 are done, update `ORCHESTRATION.md` to mark M1 as complete and move to M2 (which is largely Linux-buildable).
