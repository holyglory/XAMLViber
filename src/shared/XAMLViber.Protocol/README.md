# XAMLViber.Protocol

Wire-level types for the MCP-based debug protocol. No behavior, only data.

## Responsibilities

- Define JSON-RPC-flavored request/response/notification envelopes.
- Define tool definitions, tool calls, and tool results in MCP-compatible form.
- Define DTOs for everything that crosses a transport boundary: visual tree nodes, element properties, binding errors, exceptions, device descriptors, session descriptors.
- Versioning: every envelope carries a `ProtocolVersion`. The daemon rejects mismatched majors.

## Non-responsibilities

- No transport code — that lives in `XAMLViber.Transport`.
- No runtime or platform knowledge — those live in the `Runtime.*` assemblies.
- No MCP tool implementations — only their definitions.

## Targeting

`net10.0;netstandard2.0`. Zero external dependencies beyond `System.Text.Json`.
