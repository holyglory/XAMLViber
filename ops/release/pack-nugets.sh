#!/usr/bin/env bash
set -uo pipefail

# Pack NuGet packages for the seven library projects
# Usage: ops/release/pack-nugets.sh [--dry-run]
#
# Packages:
#  - XAMLViber.Protocol
#  - XAMLViber.Abstractions
#  - XAMLViber.Transport
#  - XAMLViber.Runtime.Core
#  - XAMLViber.Runtime.Wpf (skipped on non-Windows)
#  - XAMLViber.Runtime.Maui (skipped on non-Windows)
#  - XAMLViber.Runtime.Diagnostics
#
# Version is read from src/shared/XAMLViber.Protocol/CHANGELOG.md

source "$(dirname "$0")/../env.sh"

DRY_RUN=false
if [[ ${1:-} == "--dry-run" ]]; then
  DRY_RUN=true
fi

# Projects to pack
PROJECTS=(
  "${REPO_ROOT}/src/shared/XAMLViber.Protocol/XAMLViber.Protocol.csproj"
  "${REPO_ROOT}/src/shared/XAMLViber.Abstractions/XAMLViber.Abstractions.csproj"
  "${REPO_ROOT}/src/shared/XAMLViber.Transport/XAMLViber.Transport.csproj"
  "${REPO_ROOT}/src/runtime/XAMLViber.Runtime.Core/XAMLViber.Runtime.Core.csproj"
  "${REPO_ROOT}/src/runtime/XAMLViber.Runtime.Wpf/XAMLViber.Runtime.Wpf.csproj"
  "${REPO_ROOT}/src/runtime/XAMLViber.Runtime.Maui/XAMLViber.Runtime.Maui.csproj"
  "${REPO_ROOT}/src/runtime/XAMLViber.Runtime.Diagnostics/XAMLViber.Runtime.Diagnostics.csproj"
)

OUTPUT_DIR="${REPO_ROOT}/artifacts/nupkg"
CHANGELOG="${REPO_ROOT}/src/shared/XAMLViber.Protocol/CHANGELOG.md"

# Extract version from CHANGELOG.md
# Look for lines like "## [0.1] — 2026-04-23 — initial contracts baseline"
extract_version() {
  grep -oP '\[\K[0-9]+\.[0-9]+' "$CHANGELOG" | head -1
}

VERSION=$(extract_version)
if [[ -z "$VERSION" ]]; then
  echo "Failed to extract version from $CHANGELOG"
  exit 1
fi

echo "==============================================="
echo "NuGet Pack"
echo "==============================================="
echo "Version:     $VERSION"
echo "Output Dir:  $OUTPUT_DIR"
echo "Dry Run:     $DRY_RUN"
echo ""

mkdir -p "$OUTPUT_DIR"

SUCCESS=0
FAIL=0
SKIP=0

for project in "${PROJECTS[@]}"; do
  if [[ ! -f "$project" ]]; then
    echo "Skip: $project (not found)"
    ((SKIP++))
    continue
  fi

  project_name=$(basename "$(dirname "$project")")

  # Skip platform-specific projects on non-Windows
  case "$project_name" in
    XAMLViber.Runtime.Wpf|XAMLViber.Runtime.Maui)
      if ! is_linux_buildable "$project"; then
        echo "Skip: $project_name (platform-restricted; not buildable on Linux)"
        ((SKIP++))
        continue
      fi
      ;;
  esac

  echo "Packing: $project_name"

  if [[ "$DRY_RUN" == "true" ]]; then
    echo "  [DRY RUN] Would run:"
    echo "    dotnet pack $project \\"
    echo "      -c Release \\"
    echo "      -p:ArtifactsPath=\"$ARTIFACTS_ROOT\" \\"
    echo "      -p:PackageVersion=\"$VERSION\" \\"
    echo "      -o \"$OUTPUT_DIR\""
    ((SUCCESS++))
  else
    if dotnet pack "$project" \
      -c Release \
      -p:ArtifactsPath="$ARTIFACTS_ROOT" \
      -p:PackageVersion="$VERSION" \
      -o "$OUTPUT_DIR" > /tmp/pack_${project_name}.log 2>&1; then
      echo "  ✓ SUCCESS"
      ((SUCCESS++))
    else
      echo "  ✗ FAILED (see /tmp/pack_${project_name}.log)"
      ((FAIL++))
    fi
  fi
done

echo ""
echo "==============================================="
echo "Pack Summary"
echo "==============================================="
echo "Succeeded: $SUCCESS"
echo "Failed:    $FAIL"
echo "Skipped:   $SKIP"
echo ""

if [[ "$DRY_RUN" != "true" ]]; then
  if [[ $FAIL -eq 0 ]]; then
    echo "Computing checksums..."
    cd "$OUTPUT_DIR" || exit 1

    # Create SHA256SUMS for all .nupkg files
    sha256sum *.nupkg > SHA256SUMS 2>/dev/null || {
      echo "No .nupkg files found in $OUTPUT_DIR"
      exit 1
    }

    echo ""
    echo "NuGet packages created:"
    ls -lh *.nupkg 2>/dev/null | tail -10 || true

    echo ""
    echo "SHA256 checksums:"
    cat SHA256SUMS

    echo ""
    echo "Note: Run 'dotnet nuget sign' on maintainer's machine to sign the packages:"
    echo "  dotnet nuget sign \"${OUTPUT_DIR}\"/*.nupkg --certificate-fingerprint <fingerprint>"
  else
    echo "Some packs failed - review logs above"
    exit 1
  fi
else
  echo "[DRY RUN] No actual packing performed"
fi

exit 0
