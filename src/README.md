# src/

Source tree, grouped by role in the architecture.

| Folder | Role | Consumers |
|---|---|---|
| `shared/` | Wire protocol, transport, and interface contracts. Dependency-free. | Everyone. |
| `runtime/` | Libraries embedded in the **user's app**. Exposes an in-process MCP server. | NuGet-distributed to debuggees. |
| `daemon/` | Long-running orchestrator. Knows about solutions, builds, hot-reload, and sessions. | Clients (MCP facade, CLI, IDE). |
| `devices/` | Platform bridges — adb, iOS tooling, desktop process control. | Daemon. |
| `mcp/` | Agent-facing MCP server. Aggregates daemon + runtime tools into one surface. | Agents, `xvib`, IDE clients. |
| `cli/` | `xvib` command-line driver. Has parity with the MCP tool surface. | Humans, CI, agents without MCP. |
| `clients/` | Optional IDE extensions: VS 2026, VS Code, Rider. Thin views over the daemon. | Humans. |

## Dependency direction

```
shared/  ←──  runtime/      (runtime referenced by user apps only)
shared/  ←──  daemon/  ←──  mcp/  ←──  cli/
                 ↑             ↑       clients/
              devices/         │
                               └──  tests/
```

Nothing in `shared/` references anything else in this tree.
