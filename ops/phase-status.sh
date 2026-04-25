#!/usr/bin/env bash
set -euo pipefail

# Print current phase state and git status
# Usage: ops/phase-status.sh

source "$(dirname "$0")/env.sh"

cd "$REPO_ROOT"

echo "=========================================="
echo "Phase Status Report"
echo "=========================================="
echo ""

# Current branch
CURRENT_BRANCH=$(xvgit rev-parse --abbrev-ref HEAD)
HEAD_SHA=$(xvgit rev-parse --short HEAD)
echo "Current branch: $CURRENT_BRANCH"
echo "HEAD SHA:       $HEAD_SHA"
echo ""

# Recent commits
echo "Recent commits:"
xvgit log --oneline -10
echo ""

# Git status
echo "Working tree status:"
xvgit status -s
echo ""

# Active phases from ORCHESTRATION.md
echo "Active phases:"
if [[ -f "$REPO_ROOT/ORCHESTRATION.md" ]]; then
  sed -n '/^## Active/,/^## /p' "$REPO_ROOT/ORCHESTRATION.md" | head -n -1
else
  echo "(ORCHESTRATION.md not found)"
fi
echo ""

# Project count sanity check
if [[ -f "$REPO_ROOT/XAMLViber.sln" ]]; then
  PROJECT_COUNT=$(dotnet sln "$REPO_ROOT/XAMLViber.sln" list 2>/dev/null | grep -c '\.csproj$' || echo "0")
  echo "Projects in solution: $PROJECT_COUNT"
else
  echo "XAMLViber.sln not found"
fi
