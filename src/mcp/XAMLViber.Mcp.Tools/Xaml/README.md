# XAML tools

Source-level access to XAML files in the current solution. Edits are picked up by the HotReload engine and pushed into running sessions.

| Tool | Purpose |
|---|---|
| `read_file` | Read a file from the solution (XAML or C#). |
| `write_file` | Replace the contents of a file. |
| `apply_edit` | Apply a structured edit (range replace) to a file. |
| `hot_reload_status` | Report whether the last edit was successfully applied to each running session. |
