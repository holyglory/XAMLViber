# Diagnostics tools

Stream and snapshot observability data from a session.

| Tool | Purpose |
|---|---|
| `tail_logs` | Follow `ILogger` + platform log output (logcat, syslog, Debug.WriteLine). |
| `get_binding_errors` | Snapshot of all observed binding errors. |
| `get_exceptions` | Snapshot of first-chance/unhandled exceptions. |
| `heap_dump` | Trigger a heap dump via EventPipe and return the file path. |
| `cpu_trace` | Collect an N-second CPU trace. |
