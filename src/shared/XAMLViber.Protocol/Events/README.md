# Events/

Runtime event records — push notifications the runtime library emits to subscribed clients (visual tree changed, binding error observed, exception thrown, hot-reload applied). Clients subscribe via `IMcpClient.SubscribeAsync`. Each event is a record with `SessionId` + `Timestamp` plus event-specific payload.
