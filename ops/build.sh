#!/usr/bin/env bash
set -uo pipefail

# Restore and build all Linux-buildable projects
# Usage: ops/build.sh [--no-restore]

source "$(dirname "$0")/env.sh"

NO_RESTORE=""
if [[ ${1:-} == "--no-restore" ]]; then
  NO_RESTORE="--no-restore"
fi

# Create artifacts dir
mkdir -p "$ARTIFACTS_ROOT"

# Enumerate csproj files
CSPROJ_FILES=($(find "$REPO_ROOT/src" "$REPO_ROOT/tests" "$REPO_ROOT/samples" -name "*.csproj" 2>/dev/null || true))

if [[ ${#CSPROJ_FILES[@]} -eq 0 ]]; then
  echo "No .csproj files found"
  exit 0
fi

echo "Found ${#CSPROJ_FILES[@]} projects to process"
echo ""

PASS=0
FAIL=0
SKIP=0

for csproj in "${CSPROJ_FILES[@]}"; do
  # Extract safe name (filename without extension)
  safe_name=$(basename "$csproj" .csproj)

  # Check if buildable on Linux
  if ! is_linux_buildable "$csproj"; then
    echo "SKIP: $csproj (platform-restricted)"
    ((SKIP++))
    continue
  fi

  echo "Building: $csproj"
  if dotnet build "$csproj" \
    -c Debug \
    -p:ArtifactsPath="$ARTIFACTS_ROOT" \
    $XV_BUILD_PROPS \
    $NO_RESTORE \
    > /tmp/build_$safe_name.log 2>&1; then
    echo "  ✓ SUCCESS"
    ((PASS++))
  else
    echo "  ✗ FAILED (see /tmp/build_$safe_name.log)"
    ((FAIL++))
  fi
done

echo ""
echo "=========================================="
echo "Build Summary"
echo "=========================================="
echo "Passed:  $PASS"
echo "Failed:  $FAIL"
echo "Skipped: $SKIP"
echo ""

if [[ $FAIL -eq 0 ]]; then
  echo "All buildable projects completed successfully"
  exit 0
else
  echo "Some projects failed to build"
  exit 1
fi
