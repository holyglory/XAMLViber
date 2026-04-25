#!/usr/bin/env bash

# Orchestration toolkit environment setup
# Sourced by other scripts to establish paths and utilities

export DOTNET_ROOT=/tmp/dotnet
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export PATH="/tmp/dotnet:${PATH}"

export REPO_ROOT=/sessions/gifted-vigilant-goodall/mnt/XAMLViber
export GIT_DIR_EXTERNAL=/tmp/xamlviber.git
export ARTIFACTS_ROOT=/tmp/xv-artifacts

# xvgit: wrapper for git with external git-dir and work-tree
xvgit() {
  git --git-dir="${GIT_DIR_EXTERNAL}" --work-tree="${REPO_ROOT}" "$@"
}

# is_linux_buildable: returns 0 if csproj is buildable on Linux, 1 otherwise
# Windows projects are buildable via EnableWindowsTargeting=true (ref-assembly only).
# Android/iOS/MacCatalyst still require workloads we don't install here.
is_linux_buildable() {
  local csproj_path="$1"

  if [[ ! -f "$csproj_path" ]]; then
    return 1
  fi

  # Reject if TargetFramework(s) contains Android, iOS, or MacCatalyst
  if grep -qE '<TargetFrameworks?>[^<]*(-android|-ios|-maccatalyst)[^<]*</TargetFrameworks?>' "$csproj_path"; then
    return 1
  fi

  # Reject if Sdk attribute contains platform-specific SDKs
  if grep -qE '<Project[[:space:]]+Sdk="[^"]*Microsoft\.VisualStudio' "$csproj_path"; then
    return 1
  fi

  # MAUI (UseMaui=true) projects require the maui workload which we don't install here
  if grep -q '<UseMaui>true</UseMaui>' "$csproj_path"; then
    return 1
  fi

  return 0
}

# Extra build properties — always include EnableWindowsTargeting so net10.0-windows projects
# can be compiled on non-Windows hosts (produces IL-only output, not runnable on Linux).
export XV_BUILD_PROPS="-p:EnableWindowsTargeting=true"
