# MCP Tools Reference

XAMLViber exposes MCP tools for agent-driven interaction with XAML applications.

## Tool Categories

### Interaction Tools
- `screenshot` — Capture the current screen/window as a PNG image
- `get_visual_tree` — Retrieve the XAML element tree structure
- `get_element` — Query properties of a specific element
- `click` — Simulate a mouse click on an element
- `type` — Type text into a focused input element
- `send_key` — Send keyboard input (Escape, Enter, Tab, etc.)

### Session & Device Management
- `open_solution` — Load a Visual Studio solution for building/debugging
- `list_projects` — Enumerate projects in the loaded solution
- `list_devices` — List available devices (Desktop, Android, iOS)
- `run` — Launch and run a project on a device
- `stop` — Stop a running session
- `attach` — Attach the debugger to a running process
- `restart` — Restart a session

### Hot Reload
- `read_file` — Read the contents of a source file
- `write_file` — Write or update a source file
- `apply_edit` — Apply an incremental edit to a file
- `hot_reload_status` — Check the status of hot reload

### Debugging
- `list_debug_engines` — List available debugger engines (netcoredbg, vsdbg)
- `set_breakpoint` — Set a breakpoint at a source location
- `continue` — Resume execution after a break
- `step_into` — Step into the next function
- `step_over` — Step over the next statement
- `step_out` — Step out of the current function
- `evaluate` — Evaluate an expression in the current context
- `get_stack` — Get the call stack
- `get_locals` — Get local variables at the current frame

### Diagnostics
- `tail_logs` — Stream diagnostic logs
- `get_binding_errors` — Retrieve XAML binding errors
- `get_exceptions` — Get runtime exceptions
- `heap_dump` — Capture a heap dump for memory analysis
- `cpu_trace` — Capture a CPU trace for performance analysis

## Usage

Tools are called via the MCP protocol. From the CLI:

```bash
xvib screenshot
xvib get_visual_tree
xvib click --id "Button1"
xvib type --text "hello"
```

For agents using Claude or similar, tools are exposed as MCP functions with full schema documentation.

## Version

Tool definitions and schemas follow the protocol version in `src/shared/XAMLViber.Protocol/CHANGELOG.md`.

Current protocol version: **0.1**

See the [Protocol Reference](../../src/shared/XAMLViber.Protocol/CHANGELOG.md) for wire contract details.
