#!/usr/bin/env bash
set -uo pipefail

# Package VS Code extension
# Placeholder: VS Code extension implementation is in M8
# When M8 is complete, this script will run npm package

source "$(dirname "$0")/../env.sh"

VSCODE_DIR="${REPO_ROOT}/src/clients/XAMLViber.VSCode"
OUTPUT_DIR="${REPO_ROOT}/artifacts/vscode"

echo "==============================================="
echo "Package VS Code Extension"
echo "==============================================="
echo ""

# Check if the VS Code extension has been implemented
if [[ ! -f "${VSCODE_DIR}/package.json" ]]; then
  echo "VS Code extension not yet implemented — see M8"
  echo "Expected: ${VSCODE_DIR}/package.json"
  echo ""
  echo "When M8.P1 completes, this script will:"
  echo "  1. Run 'npm ci' to install dependencies"
  echo "  2. Run 'npm run package' to create a .vsix"
  echo "  3. Copy the .vsix to ${OUTPUT_DIR}/"
  echo ""
  exit 0
fi

# If package.json exists but is minimal (e.g., placeholder), skip
if ! grep -q '"name"' "${VSCODE_DIR}/package.json"; then
  echo "VS Code extension is not yet fully implemented — see M8"
  exit 0
fi

echo "Found package.json, proceeding with packaging..."
echo ""

mkdir -p "$OUTPUT_DIR"

cd "${VSCODE_DIR}" || exit 1

echo "Installing dependencies..."
if ! npm ci 2>&1; then
  echo "Failed to install dependencies"
  exit 1
fi

echo ""
echo "Packaging extension..."
if ! npm run package 2>&1; then
  echo "Failed to package extension"
  exit 1
fi

# Find the generated .vsix and copy it
echo ""
echo "Copying .vsix to output directory..."
if ! cp *.vsix "${OUTPUT_DIR}/" 2>/dev/null; then
  echo "Warning: Could not find generated .vsix file"
  exit 1
fi

echo ""
echo "Successfully packaged VS Code extension"
echo "Output: $(ls -1 ${OUTPUT_DIR}/*.vsix 2>/dev/null | head -1)"
echo ""
echo "Note: To publish to VS Code Marketplace, run:"
echo "  vsce publish --pat <personal-access-token> <path-to-.vsix>"
