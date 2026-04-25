#!/usr/bin/env bash
set -uo pipefail

# Run all Linux-runnable test projects
# Usage: ops/test.sh

source "$(dirname "$0")/env.sh"

# Create artifacts dir
mkdir -p "$ARTIFACTS_ROOT"

# Enumerate test csproj files
TEST_CSPROJ_FILES=($(find "$REPO_ROOT/tests" -name "*.csproj" 2>/dev/null || true))

if [[ ${#TEST_CSPROJ_FILES[@]} -eq 0 ]]; then
  echo "No test projects found"
  exit 0
fi

echo "Found ${#TEST_CSPROJ_FILES[@]} test projects"
echo ""

PASS=0
FAIL=0
SKIP=0

for csproj in "${TEST_CSPROJ_FILES[@]}"; do
  safe_name=$(basename "$csproj" .csproj)

  # Check if buildable on Linux
  if ! is_linux_buildable "$csproj"; then
    echo "SKIP: $csproj (platform-restricted)"
    ((SKIP++))
    continue
  fi

  echo "Testing: $csproj"
  if dotnet test "$csproj" \
    -c Debug \
    --no-restore \
    -p:ArtifactsPath="$ARTIFACTS_ROOT" \
    --logger "console;verbosity=minimal" \
    > /tmp/test_$safe_name.log 2>&1; then
    echo "  ✓ PASSED"
    ((PASS++))
  else
    echo "  ✗ FAILED (see /tmp/test_$safe_name.log)"
    ((FAIL++))
  fi
done

echo ""
echo "=========================================="
echo "Test Summary"
echo "=========================================="
echo "Passed:  $PASS"
echo "Failed:  $FAIL"
echo "Skipped: $SKIP"
echo ""

if [[ $FAIL -eq 0 ]]; then
  echo "All runnable tests passed"
  exit 0
else
  echo "Some tests failed"
  exit 1
fi
