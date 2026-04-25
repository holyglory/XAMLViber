# Debug tools

Exposed only when the `Daemon.DebugAdapter` subsystem is enabled (netcoredbg present on the host). For most agent workflows, the Inspection and Diagnostics tools suffice.

| Tool | Purpose |
|---|---|
| `set_breakpoint` | Add a (conditional) breakpoint. |
| `continue` | Resume execution after a hit. |
| `step` | Step over/into/out. |
| `evaluate` | Evaluate a C# expression in the current frame. |
| `get_stack` | Return the managed call stack. |
| `get_locals` | Return locals at the top (or a specified) frame. |
