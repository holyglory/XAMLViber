# XAMLViber.Daemon.HotReload

Watches source files and pushes updates into running sessions without a restart. Two paths:

- **XAML** — when a `.xaml` file changes, ship the new text to every session whose project owns that file; the runtime's `IHotReloadClient.ApplyXamlAsync` rebuilds the visual tree.
- **Code** — when a `.cs` file changes, compile a metadata delta via Roslyn's `EmitBaseline` + `EmitDifference` and ship the IL/PDB deltas via `IHotReloadClient.ApplyMetadataUpdateAsync`. This is the same plumbing `dotnet watch` uses.

The engine is `IHostedService`-compatible and can be stopped/restarted without dropping sessions.
