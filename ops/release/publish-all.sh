#!/usr/bin/env bash
set -uo pipefail

# Publish both daemon and CLI for all compatible RIDs on this host
# This script detects the host RID and publishes both binaries
# Cross-platform publish may fail gracefully if the host cannot build for that RID

source "$(dirname "$0")/../env.sh"

CONFIGURATION="${1:-Release}"
OUTPUT_DIR="${2:-artifacts}"

echo "==============================================="
echo "XAMLViber Release Publishing"
echo "==============================================="
echo "Configuration: $CONFIGURATION"
echo "Output Dir:   $OUTPUT_DIR"
echo ""

# Detect host RID
detect_host_rid() {
  local os=$(dotnet --info | grep "OS Platform" | head -1 | grep -oE "Linux|Windows|macOS" || echo "")
  local arch=$(dotnet --info | grep "Architecture" | head -1 | grep -oE "x64|arm64" || echo "")

  case "$os:$arch" in
    Linux:x64) echo "linux-x64" ;;
    Windows:x64) echo "win-x64" ;;
    macOS:x64) echo "osx-x64" ;;
    macOS:arm64) echo "osx-arm64" ;;
    *) echo ""; return 1 ;;
  esac
}

HOST_RID=$(detect_host_rid) || {
  echo "Failed to detect host RID"
  exit 1
}

echo "Host RID: $HOST_RID"
echo ""

# Determine which RIDs to build
# On Linux, we can build for linux-x64 and potentially cross-build for windows/macos
# On macOS, we can build for macos variants and potentially cross-build others
# On Windows, we can build for win-x64 and potentially others

case "$HOST_RID" in
  linux-x64)
    RIDS=("linux-x64")
    echo "Note: Linux host can cross-publish to win-x64/osx-* if the .NET runtime is available"
    echo "Attempting to publish for linux-x64 only (safest path)"
    ;;
  win-x64)
    RIDS=("win-x64")
    echo "Note: Windows host can cross-publish to other RIDs if configured"
    echo "Publishing for win-x64 only (safest path)"
    ;;
  osx-x64)
    RIDS=("osx-x64" "osx-arm64")
    echo "macOS host - can build for both Apple Silicon and Intel"
    ;;
  osx-arm64)
    RIDS=("osx-arm64" "osx-x64")
    echo "macOS host - can build for both Apple Silicon and Intel"
    ;;
  *)
    echo "Unknown host RID: $HOST_RID"
    exit 1
    ;;
esac

echo ""
echo "RIDs to publish: ${RIDS[*]}"
echo ""

DAEMON_SUCCESS=0
DAEMON_FAIL=0
CLI_SUCCESS=0
CLI_FAIL=0
SKIPPED=0

for rid in "${RIDS[@]}"; do
  echo "----------------------------------------------"
  echo "Publishing for RID: $rid"
  echo "----------------------------------------------"

  # Try to publish daemon
  if bash "$(dirname "$0")/publish-daemon.sh" --rid "$rid" --configuration "$CONFIGURATION" --output-dir "$OUTPUT_DIR" 2>&1; then
    ((DAEMON_SUCCESS++))
  else
    echo "Warning: Failed to publish daemon for $rid"
    ((DAEMON_FAIL++))
  fi

  echo ""

  # Try to publish CLI
  if bash "$(dirname "$0")/publish-cli.sh" --rid "$rid" --configuration "$CONFIGURATION" --output-dir "$OUTPUT_DIR" 2>&1; then
    ((CLI_SUCCESS++))
  else
    echo "Warning: Failed to publish CLI for $rid"
    ((CLI_FAIL++))
  fi

  echo ""
done

echo "==============================================="
echo "Publish Summary"
echo "==============================================="
echo "Daemon: $DAEMON_SUCCESS succeeded, $DAEMON_FAIL failed"
echo "CLI:    $CLI_SUCCESS succeeded, $CLI_FAIL failed"
echo ""

if [[ $DAEMON_FAIL -eq 0 && $CLI_FAIL -eq 0 ]]; then
  echo "All publishes completed successfully"
  echo ""
  echo "Artifacts:"
  find "$OUTPUT_DIR" -type f -name "SHA256SUMS*" -o -name "xvib*" -o -name "xamlviber-daemon*" 2>/dev/null | sort || true
  exit 0
else
  echo "Some publishes failed - see details above"
  exit 1
fi
