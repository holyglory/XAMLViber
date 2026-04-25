#!/usr/bin/env bash
set -uo pipefail

# Package VS 2026 VSIX extension
# Placeholder: VSIX implementation is in M8
# When M8 is complete, this script will build the VSIX

source "$(dirname "$0")/../env.sh"

VSIX_CSPROJ="${REPO_ROOT}/src/clients/XAMLViber.VSExtension/XAMLViber.VSExtension.csproj"
OUTPUT_DIR="${REPO_ROOT}/artifacts/vsix"

echo "==============================================="
echo "Package VS 2026 VSIX Extension"
echo "==============================================="
echo ""

# Check if the VSIX project exists and has real content
if [[ ! -f "$VSIX_CSPROJ" ]]; then
  echo "VS 2026 extension not yet implemented — see M8"
  echo "Expected: $VSIX_CSPROJ"
  echo ""
  echo "When M8.P4 completes, this script will:"
  echo "  1. Run 'dotnet build' on the VSIX csproj"
  echo "  2. Copy the resulting .vsix to ${OUTPUT_DIR}/"
  echo ""
  exit 0
fi

# Check if the csproj is a real project (contains actual ProjectReference or ItemGroup)
if ! grep -qE '<ProjectReference|<ItemGroup|<PackageReference' "$VSIX_CSPROJ"; then
  echo "VS 2026 extension not yet fully implemented — see M8"
  echo ""
  exit 0
fi

echo "Found VS Extension project, proceeding with packaging..."
echo ""

mkdir -p "$OUTPUT_DIR"

echo "Building VS Extension..."
if ! dotnet build "$VSIX_CSPROJ" \
  -c Release \
  -p:DeployExtension=false \
  -p:ArtifactsPath="$ARTIFACTS_ROOT" 2>&1; then
  echo "Failed to build VS Extension"
  exit 1
fi

echo ""
echo "Locating .vsix output..."
# The VSIX should be in /tmp/xv-artifacts/bin/XAMLViber.VSExtension/Release/ or similar
VSIX_PATH=$(find "$ARTIFACTS_ROOT" -name "*.vsix" -type f 2>/dev/null | head -1)

if [[ -z "$VSIX_PATH" ]] || [[ ! -f "$VSIX_PATH" ]]; then
  echo "Warning: Could not find generated .vsix file"
  echo "Expected location: ${ARTIFACTS_ROOT}/bin/XAMLViber.VSExtension/Release/*.vsix"
  exit 1
fi

echo "Found: $VSIX_PATH"
cp "$VSIX_PATH" "$OUTPUT_DIR/"

echo ""
echo "Successfully packaged VS Extension"
echo "Output: $(ls -1 ${OUTPUT_DIR}/*.vsix 2>/dev/null | head -1)"
echo ""
echo "Note: To publish to Visual Studio Marketplace, manually sign the VSIX manifest"
echo "and upload at: https://marketplace.visualstudio.com/"
