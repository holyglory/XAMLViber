# XAMLViber.Runtime.Diagnostics

Cross-platform diagnostics collector. Captures:

- Binding errors (WPF `PresentationTraceSources.DataBindingSource`, MAUI binding diagnostics).
- Unhandled and first-chance exceptions.
- `ILogger` output filtered by severity.
- Perf counters via `System.Diagnostics.Metrics`.
- EventPipe sessions for CPU and GC traces (via `DiagnosticsClient`).

Consumers (the MCP tools under `Mcp.Tools.Diagnostics`) pull snapshots or subscribe to streams.

## Targeting

`net10.0;netstandard2.0`.
