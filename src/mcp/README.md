# src/mcp/

The agent-facing MCP surface. This is the primary way an agent — Claude, Codex, anything else — drives the toolchain.

| Project | Role |
|---|---|
| `XAMLViber.Mcp.Facade` | Single MCP endpoint that aggregates daemon-local tools and forwards session-scoped tools to the per-session runtime. |
| `XAMLViber.Mcp.Tools` | Concrete tool implementations, organized by category. Each category is a folder. |

## Contract

The facade presents one flat tool namespace. Session-scoped tools accept `sessionId` as a required argument. Tools that operate on a solution operate on the "current" solution attached to the daemon (set via `open_solution`).

## Tool categories

| Category | Folder | Examples |
|---|---|---|
| Solution | `Tools/Solution/` | `open_solution`, `list_projects`, `get_project_graph`, `get_diagnostics` |
| Lifecycle | `Tools/Lifecycle/` | `run`, `stop`, `attach`, `restart`, `deploy_to_device`, `list_devices` |
| Inspection | `Tools/Inspection/` | `screenshot`, `get_visual_tree`, `get_element`, `get_properties`, `query_xaml` |
| Interaction | `Tools/Interaction/` | `click`, `type`, `swipe`, `scroll`, `send_key`, `wait_for` |
| Xaml | `Tools/Xaml/` | `read_file`, `write_file`, `apply_edit`, `hot_reload_status` |
| Diagnostics | `Tools/Diagnostics/` | `tail_logs`, `get_binding_errors`, `get_exceptions`, `heap_dump`, `cpu_trace` |
| Debug | `Tools/Debug/` | `set_breakpoint`, `continue`, `step`, `evaluate`, `get_stack`, `get_locals` |
