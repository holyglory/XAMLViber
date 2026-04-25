# XAMLViber.VSExtension

Visual Studio 2026 extension using the VisualStudio.Extensibility SDK (out-of-proc, `net10.0`). Surfaces the daemon as:

- A tool window with the visual tree and element inspector.
- Gutter markers on XAML/C# files indicating live binding errors.
- Commands: "Start XAMLViber session", "Attach to running debuggee", "Apply XAML hot reload now".
- A DAP bridge (optional) that surfaces `netcoredbg` breakpoints in the VS debugger UI.

Never contains business logic; all work is performed by the daemon.
