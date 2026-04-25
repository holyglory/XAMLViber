# XAMLViber.Transport

Transport primitives that carry `XAMLViber.Protocol` messages. Knows nothing about the messages themselves — just framing, reconnection, and auth.

## Responsibilities

- `ITransport` abstraction with two implementations: WebSocket (loopback by default, adb/iOS-proxied for devices) and named pipe (loopback only, lower-overhead fallback).
- Message framing for non-WebSocket transports.
- Bearer-token handshake. Tokens are minted per session by the daemon/runtime and written to a well-known local file the client can read.
- Reconnection with backoff.

## Non-responsibilities

- No MCP method dispatch — that lives in `McpServerHost` (runtime) and `McpFacadeServer` (daemon).
- No knowledge of JSON-RPC — transports see bytes.

## Targeting

`net10.0;netstandard2.0`.
