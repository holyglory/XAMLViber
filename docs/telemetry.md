# XAMLViber Telemetry

## Overview

XAMLViber has **hard opt-in** telemetry. **No data leaves the machine by default.** Users must explicitly enable telemetry through the CLI before any diagnostic data is collected or transmitted.

## Design Principle

**Hard Opt-In:** Telemetry is disabled by default and requires explicit user consent. This differs from "soft opt-in" (collect unless user opts out) or "silent collection" (no notice to user). We chose hard opt-in to prioritize user privacy and trust.

## What Would Be Collected (If Opted In)

If a user explicitly enables telemetry, the following anonymous diagnostic data may be collected locally:

### Usage Statistics
- Count of tool invocations by tool name (e.g., `screenshot` called 42 times)
- Count of sessions by type (WPF, MAUI, Android, iOS)
- Frequency of hot reload application
- Debugger engine usage (netcoredbg vs. vsdbg)

### Runtime Health
- Daemon startup success/failure
- Runtime initialization success/failure
- Count of errors encountered by category
- Duration of key operations (session startup, hot reload apply time)

### Crash Reports
- Stack traces of unhandled exceptions (with PII scrubbed)
- Runtime version and environment
- Active tools at time of crash

### Data NOT Collected
- Source code (XAML, C#, or any user content)
- User identity (names, email, machine name)
- IP addresses or network information
- File paths (unless necessary for crash context; then anonymized)
- Passwords or tokens
- Application business logic or data

## How to Opt In

**Placeholder for v0.1:** The following command will enable telemetry (not yet implemented):

```bash
xvib telemetry enable
```

This command will:
1. Show the user a summary of what data will be collected
2. Ask for explicit confirmation
3. Write an `enable` marker to the local telemetry config file

**Confirmation Required:** Users must explicitly type "yes" or similar confirmation; there is no default acceptance or timeout-based auto-enable.

## How to Inspect Data Before Transmission

**Placeholder for v0.1:** The following command will preview collected data (not yet implemented):

```bash
xvib telemetry preview
```

This command will:
1. Display all data that has been collected locally since the last transmission
2. Show when the next transmission is scheduled (if any)
3. Provide a summary of anonymization rules applied

## How to Opt Out or Disable

To disable telemetry at any time:

```bash
xvib telemetry disable
```

This immediately stops collection and clears any pending data.

## Transmission Endpoint

**Not defined in v0.1.** When transmission is implemented in a future phase:

- Endpoint will be published in these docs
- Transmission will use HTTPS only
- Transmission will be logged locally so users know when it happens
- Users can inspect the raw transmission via `xvib telemetry preview` before it is sent

## Compliance

### GDPR

- **Lawful basis:** Explicit consent (hard opt-in)
- **Data controller:** XAMLViber maintainers
- **Retention:** To be defined (likely: 90 days locally, aggregated metrics retained longer)
- **Right to delete:** `xvib telemetry disable` and `xvib telemetry clear` will purge all local data

### Other Regulations

- **CCPA (California):** User has right to opt out and data deletion
- **UK DPA 2018:** Same as GDPR
- **Other jurisdictions:** Hard opt-in satisfies most privacy frameworks

## No IP Logging

- IP addresses will **not** be logged or transmitted
- Transmission happens over HTTPS; the ISP/network may see the destination domain but not the payload

## Local Data Retention Policy

**Placeholder for v0.1:**

- Collected data is stored locally in `~/.xamlviber/telemetry/` (or platform-specific equivalent)
- Transmission clears the local cache
- Automatic cleanup: data older than 90 days (configurable) is deleted
- Users can manually clear with: `xvib telemetry clear`

## Security

- Telemetry data is never transmitted unencrypted
- Transmission endpoint will use certificate pinning (details TBD)
- Daemon validates endpoint certificate before transmission

## Future Enhancements

The following features are deferred beyond v0.1:

- Integration with crash reporting service (e.g., Sentry)
- Transmission scheduling and batching
- Aggregate dashboard (for maintainers to see trends)
- User segmentation for feature experiments
- Telemetry sampling (if transmission volume becomes large)

## Questions?

For privacy questions or to report telemetry concerns:

- Open an issue on GitHub with the `privacy` or `telemetry` label
- Contact the maintainers privately (see SECURITY.md)

---

**Last updated:** 2026-04-24  
**Status:** v0.1 design (implementation deferred)
