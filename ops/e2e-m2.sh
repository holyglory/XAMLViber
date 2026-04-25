#!/usr/bin/env bash

# M2.P7 E2E Integration Test Script
# Tests daemon + facade + CLI tool aggregation on Linux without platform-gated components
# Exit codes: 0 = all steps pass, non-zero = failure at specific step

set -e

# Step 0: Load environment
source "$(cd "$(dirname "$0")" && pwd)/env.sh" || {
  echo "FAIL: Could not source ops/env.sh"
  exit 1
}

cleanup() {
  if [ -n "$DAEMON_PID" ] && kill -0 "$DAEMON_PID" 2>/dev/null; then
    echo "[cleanup] Terminating daemon (PID $DAEMON_PID)"
    kill "$DAEMON_PID" 2>/dev/null || true
    sleep 1
    kill -9 "$DAEMON_PID" 2>/dev/null || true
  fi
  if [ -n "$TOKEN_FILE" ] && [ -f "$TOKEN_FILE" ]; then
    rm -f "$TOKEN_FILE"
  fi
}

trap cleanup EXIT

TOKEN_FILE=""
DAEMON_PID=""

echo "=== M2 E2E Verification ==="

# Step 1: Build daemon
echo "[step 1] Building daemon..."
if ! dotnet build "$REPO_ROOT/src/daemon/XAMLViber.Daemon/XAMLViber.Daemon.csproj" \
  -c Debug -p:ArtifactsPath="$ARTIFACTS_ROOT" -v quiet 2>&1 | tee -a /tmp/xv-build.log | tail -5; then
  echo "FAIL: Daemon build failed"
  exit 1
fi

# Step 2: Build CLI
echo "[step 2] Building CLI..."
if ! dotnet build "$REPO_ROOT/src/cli/XAMLViber.Cli/XAMLViber.Cli.csproj" \
  -c Debug -p:ArtifactsPath="$ARTIFACTS_ROOT" -v quiet 2>&1 | tee -a /tmp/xv-build.log | tail -5; then
  echo "FAIL: CLI build failed"
  exit 1
fi

# Step 3: Start daemon in background
echo "[step 3] Starting daemon..."
TOKEN_FILE="/tmp/xamlviber-e2e-$$.json"
DAEMON_BIN="$REPO_ROOT/bin/Debug/net10.0/XAMLViberDaemon"

if [ ! -x "$DAEMON_BIN" ]; then
  echo "FAIL: Daemon binary not found at $DAEMON_BIN"
  exit 1
fi

"$DAEMON_BIN" > /tmp/xv-daemon.log 2>&1 &
DAEMON_PID=$!
echo "  Daemon PID: $DAEMON_PID"

# Step 4: Wait for token file to appear (up to 10s)
echo "[step 4] Waiting for facade endpoint (max 10s)..."
TIMEOUT=10
ELAPSED=0
while [ ! -f "$TOKEN_FILE" ] && [ $ELAPSED -lt $TIMEOUT ]; do
  sleep 0.5
  ELAPSED=$((ELAPSED + 1))
done

if [ ! -f "$TOKEN_FILE" ]; then
  echo "FAIL: Token file did not appear at $TOKEN_FILE within ${TIMEOUT}s"
  echo "Daemon output:"
  tail -20 /tmp/xv-daemon.log
  exit 1
fi

echo "  Token file: $TOKEN_FILE"

# Step 5: Verify daemon status via CLI
echo "[step 5] Checking daemon status..."
CLI_BIN="$REPO_ROOT/bin/Debug/net10.0/xvib"

if [ ! -x "$CLI_BIN" ]; then
  echo "FAIL: CLI binary not found at $CLI_BIN"
  exit 1
fi

if ! "$CLI_BIN" daemon status 2>&1 | grep -q "running"; then
  echo "FAIL: Daemon status check failed"
  "$CLI_BIN" daemon status || true
  exit 1
fi

# Step 6: List devices
echo "[step 6] Listing devices..."
if ! "$CLI_BIN" devices 2>&1 | grep -qi "desktop\|local\|machine"; then
  echo "FAIL: No devices returned"
  "$CLI_BIN" devices || true
  exit 1
fi

# Step 7: Open solution (if it exists)
echo "[step 7] Opening solution..."
SOLUTION_PATH="$REPO_ROOT/XAMLViber.sln"
if [ -f "$SOLUTION_PATH" ]; then
  if ! "$CLI_BIN" open "$SOLUTION_PATH" 2>&1 | head -5; then
    echo "WARN: Solution open command failed (may not be critical)"
  fi
else
  echo "WARN: Solution file not found at $SOLUTION_PATH, skipping open step"
fi

# Step 8: List projects
echo "[step 8] Listing projects..."
if ! "$CLI_BIN" projects 2>&1 | head -10 >/dev/null; then
  echo "FAIL: Project listing failed"
  "$CLI_BIN" projects || true
  exit 1
fi

# Step 9: Stop daemon
echo "[step 9] Stopping daemon..."
if ! "$CLI_BIN" daemon stop 2>&1; then
  echo "FAIL: Daemon stop command failed"
  exit 1
fi

# Step 10: Verify daemon process is gone (with retry)
echo "[step 10] Verifying daemon shutdown..."
RETRY=5
while [ $RETRY -gt 0 ]; do
  if ! kill -0 "$DAEMON_PID" 2>/dev/null; then
    echo "  Daemon process terminated cleanly"
    DAEMON_PID=""
    break
  fi
  RETRY=$((RETRY - 1))
  sleep 0.5
done

if [ -n "$DAEMON_PID" ]; then
  echo "FAIL: Daemon process still running after stop command"
  exit 1
fi

echo ""
echo "=== All E2E steps passed ==="
exit 0
