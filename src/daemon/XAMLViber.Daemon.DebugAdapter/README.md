# XAMLViber.Daemon.DebugAdapter

Optional subsystem. Fronts **netcoredbg** (Samsung's MIT-licensed .NET debugger, speaks the Debug Adapter Protocol) so breakpoint-level debugging is available to agents that want it.

Microsoft's `vsdbg` is license-restricted to VS/VS Code/Rider and cannot be redistributed, so it is explicitly not used here.

The daemon exposes DAP to clients (VS Code can attach directly) and wraps a subset of DAP calls as MCP tools under `Mcp.Tools.Debug` (`set_breakpoint`, `continue`, `step`, `evaluate`, `get_stack`, `get_locals`).

For the many agent tasks that never need stepping — inspecting, clicking, reading state via the runtime library — this subsystem can be left disabled.
