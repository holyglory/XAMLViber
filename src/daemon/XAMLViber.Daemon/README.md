# XAMLViber.Daemon

The orchestrator host. Owns:

- The session registry (one session per running debuggee).
- The transport server (WebSocket on a loopback port by default, plus a named-pipe fallback).
- Hot-reload, build, and debug-adapter subsystems (composed in via DI).
- The well-known token file so clients can auto-discover.

Ships as a single-file executable (`dotnet publish -p:PublishSingleFile=true -p:SelfContained=true`), runnable cross-platform.
