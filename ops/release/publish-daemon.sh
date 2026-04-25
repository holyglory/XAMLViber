#!/usr/bin/env bash
set -uo pipefail

# Publish the XAMLViber Daemon as a single-file executable
# Usage: ops/release/publish-daemon.sh [--rid <rid>] [--configuration <config>] [--output-dir <dir>]
#
# Valid RIDs: win-x64, linux-x64, osx-arm64, osx-x64
# Default: auto-detected from 'dotnet --info'
# Default config: Release
# Default output: artifacts/

source "$(dirname "$0")/../env.sh"

DAEMON_CSPROJ="${REPO_ROOT}/src/daemon/XAMLViber.Daemon/XAMLViber.Daemon.csproj"
RID=""
CONFIGURATION="Release"
OUTPUT_DIR="artifacts"

# Helper to detect host RID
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

# Parse arguments
while [[ $# -gt 0 ]]; do
  case "$1" in
    --rid) RID="$2"; shift 2 ;;
    --configuration) CONFIGURATION="$2"; shift 2 ;;
    --output-dir) OUTPUT_DIR="$2"; shift 2 ;;
    *) echo "Unknown option: $1"; exit 1 ;;
  esac
done

# Auto-detect RID if not provided
if [[ -z "$RID" ]]; then
  RID=$(detect_host_rid) || {
    echo "Failed to detect host RID from 'dotnet --info'"
    exit 1
  }
  echo "Auto-detected RID: $RID"
fi

# Validate RID
case "$RID" in
  win-x64|linux-x64|osx-arm64|osx-x64) ;;
  *) echo "Invalid RID: $RID (must be one of: win-x64, linux-x64, osx-arm64, osx-x64)"; exit 1 ;;
esac

# Ensure output directory exists
mkdir -p "${OUTPUT_DIR}/${RID}"

echo "Publishing XAMLViber.Daemon..."
echo "  RID:         $RID"
echo "  Configuration: $CONFIGURATION"
echo "  Output:      ${OUTPUT_DIR}/${RID}"
echo ""

# Publish
if ! dotnet publish "$DAEMON_CSPROJ" \
  -c "$CONFIGURATION" \
  -r "$RID" \
  -p:PublishSingleFile=true \
  -p:SelfContained=true \
  -p:ArtifactsPath="$ARTIFACTS_ROOT" \
  -o "${OUTPUT_DIR}/${RID}/" 2>&1; then
  echo "Failed to publish daemon for $RID"
  exit 1
fi

# Compute SHA-256
echo ""
echo "Computing checksums..."
if [[ "$RID" == "win-x64" ]]; then
  binary_name="xamlviber-daemon.exe"
else
  binary_name="xamlviber-daemon"
fi

if [[ ! -f "${OUTPUT_DIR}/${RID}/${binary_name}" ]]; then
  echo "Warning: expected binary not found at ${OUTPUT_DIR}/${RID}/${binary_name}"
  echo "Listing output directory:"
  ls -la "${OUTPUT_DIR}/${RID}/" || true
  exit 1
fi

cd "${OUTPUT_DIR}/${RID}" || exit 1
sha256sum "$binary_name" > SHA256SUMS || exit 1
cat SHA256SUMS

echo ""
echo "Successfully published daemon for $RID"
