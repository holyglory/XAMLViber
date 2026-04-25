#!/usr/bin/env bash
set -euo pipefail

# Merge a branch into main
# Usage: ops/integrate.sh <branch-name>

source "$(dirname "$0")/env.sh"

if [[ $# -lt 1 ]]; then
  echo "Usage: ops/integrate.sh <branch-name>" >&2
  exit 1
fi

BRANCH_NAME="$1"

# Verify the branch exists
if ! xvgit rev-parse --verify "$BRANCH_NAME" > /dev/null 2>&1; then
  echo "ERROR: Branch '$BRANCH_NAME' does not exist" >&2
  exit 1
fi

# Check working tree is clean
if ! xvgit diff --quiet 2>/dev/null; then
  echo "ERROR: Working tree has unstaged changes" >&2
  exit 1
fi

if ! xvgit diff --cached --quiet 2>/dev/null; then
  echo "ERROR: Index has staged changes" >&2
  exit 1
fi

# Checkout main
xvgit checkout main

# Merge with --no-ff
MERGE_MSG="Merge $BRANCH_NAME into main"
xvgit merge --no-ff "$BRANCH_NAME" \
  -m "$MERGE_MSG" \
  -c user.name=XAMLViber \
  -c user.email=orch@xv.local

# Get the resulting HEAD sha
HEAD_SHA=$(xvgit rev-parse --short HEAD)

# Print summary
echo "Merged into main at $HEAD_SHA"
xvgit log --oneline -1

# Show files changed in the merge
echo ""
echo "Files changed in merge:"
xvgit diff --name-status HEAD~1..HEAD
