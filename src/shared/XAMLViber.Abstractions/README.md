# XAMLViber.Abstractions

Interfaces that cross the process boundary between the runtime library (inside the user's app) and the daemon (orchestrator). Also hosts the interfaces consumed by the daemon from the device bridges.

## Responsibilities

- Platform-agnostic contracts for visual tree inspection, input simulation, XAML source access, and diagnostics.
- Session and device abstractions for the daemon side.
- Server/client abstractions for the MCP host embedded in the runtime library.

## Rule of thumb

If a WPF and a MAUI implementation would share the same signature, the interface belongs here. If the signature itself needs to differ, the abstraction is wrong and should be lifted until a shared form exists.

## Targeting

`net10.0;netstandard2.0` so both modern daemons and legacy WPF apps can consume it.
