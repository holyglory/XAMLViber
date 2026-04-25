# XAMLViber.Protocol changelog

## [Unreleased]
(Nothing yet.)

## [0.1] — 2026-04-23 — initial contracts baseline

Baseline of the wire protocol. Entries listed here are the authoritative contract of version 0.1; any change to their shape is a breaking change requiring a `ProtocolVersion` major bump.

### Messages
- `McpMessage` (abstract), `McpRequest`, `McpResponse`, `McpNotification`
- `McpError` record with Code, Message, and optional Data

### DTOs
- `VisualTreeNode`, `Rect` struct
- `ElementProperty`, `PropertyValueSource` enum
- `BindingError`
- `DeviceInfo`, `DeviceKind` enum (Desktop, Android, iOS variants)
- `SessionInfo`, `SessionState` enum
- `DiagnosticEntry`, `DiagnosticSeverity` enum

### Tools
- `ToolDefinition`, `ToolSchema`
- `ToolCall`, `ToolResult`
- `ToolContent` (abstract), `TextToolContent`, `ImageToolContent`, `JsonToolContent`

### Events
- `RuntimeEvent` (abstract record)
- `VisualTreeChangedEvent`
- `BindingErrorEvent`
- `ExceptionEvent`
- `HotReloadAppliedEvent`

### Protocol
- `ProtocolVersion` struct with `Current = (0, 1)`

## Review notes (v0.1 baseline)

### Sufficiency for M1 and M2

**M1 Requirements (WPF Agent Loop):**
M1.P4 requires tools: `screenshot`, `get_visual_tree`, `get_element`, `click`, `type`. The protocol contracts are sufficient:
- `ToolDefinition` and `ToolSchema` cover tool descriptor and input/output schemas.
- `ToolCall` and `ToolResult` with `ToolContent` variants support all return types (text, image, JSON).
- `VisualTreeNode` with element properties and structure supports tree inspection.
- `Rect` and element properties support element location and state queries.
- `IMcpServer.CallToolAsync()` in Abstractions provides the execution interface.

**M2 Requirements (Daemon Orchestration):**
M2.P5 expands the tool set to include session management (`open_solution`, `run`, `stop`, `attach`, `list_devices`) and continues M1 inspection/interaction tools. The protocol supports this:
- `SessionInfo` and `SessionState` enum cover session lifecycle.
- `DeviceInfo` and `DeviceKind` enum support multi-device querying.
- `RuntimeEvent` and its subclasses (VisualTreeChangedEvent, BindingErrorEvent, ExceptionEvent, HotReloadAppliedEvent) establish the fan-out notification pattern for async updates.
- `IMcpClient.SubscribeAsync()` in Abstractions provides subscription capability.

**Verdict:** Contracts are sufficient for M1 and M2 as specified.

### Inconsistencies noted but not changed

1. **Optional Attributes in VisualTreeNode:** The `Children` field is required `IReadOnlyList<VisualTreeNode>`, but `Attributes` is nullable `IReadOnlyDictionary<string, string>?`. This is intentional (Children always exist, Attributes are sparse), but worth noting as a minor asymmetry.

2. **Required members policy:** Some records use `required` (e.g., `McpRequest.Id`, `McpRequest.Method`), others do not (e.g., `ToolResult.Content` is non-null but not marked required). The policy is inconsistent but workable at v0.1 because serialization handles non-required fields as nulls/defaults.

3. **EventHandler vs IAsyncEnumerable:** `IMcpClient.SubscribeAsync()` returns `IAsyncEnumerable<object>` (untyped), while `ISession` event handlers use typed `EventHandler<EventArgs>` delegates. This is acceptable (low-level client subscription vs. high-level session events), but the type asymmetry might confuse consumers. Not a contract blocker.

4. **ToString() in ProtocolVersion:** The `ToString()` method in `ProtocolVersion` throws `NotImplementedException`. This is a placeholder that should be implemented before v0.1 ships (simple formatted string like "0.1"). Not a breaking issue for protocol, but noted for M0.P5 or M1.P2.

### Gaps (none blocking v0.1 close)

No gaps identified that block M0 exit. M1 and M2 can proceed with current contracts. Future milestones (M3+) may require extension (hot reload apply results, diagnostics streaming), but those are additive changes.
