# src/cli/

The `xvib` command-line driver. Every subcommand is a 1:1 wrapper over an MCP tool with the same name, so agents that can only run shell commands get full access to the toolchain.

`xvib` connects to the daemon over its local socket; if the daemon isn't running, it starts one on demand (or fails with an explicit message in CI-like non-interactive modes).
