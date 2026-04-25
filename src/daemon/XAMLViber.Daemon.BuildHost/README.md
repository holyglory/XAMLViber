# XAMLViber.Daemon.BuildHost

Wraps MSBuild and the `dotnet` CLI. Provides:

- `SolutionLoader` — opens `.sln`/`.slnx` via `MSBuildWorkspace`.
- `ProjectGraph` — project + dependency graph, per-project TFMs, runnability.
- `BuildRunner` — `dotnet build`/`run`/`publish` invocation with structured log capture.
- `DiagnosticsAggregator` — flattens compiler/analyzer diagnostics from a build into the MCP surface.

Does **not** depend on Visual Studio MSBuild. Uses the command-line .NET SDK MSBuild only.
