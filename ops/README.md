# Orchestration Toolkit

Scripts for building, testing, and integrating XAMLViber phases. All scripts are sourced from `ops/env.sh` which sets up paths, toolchain configuration, and git wrapper.

## env.sh

Sets up environment variables and utilities for other scripts. Exports `DOTNET_ROOT`, `PATH`, `REPO_ROOT`, `GIT_DIR_EXTERNAL`, `OBJ_ROOT`, `BIN_ROOT`. Defines `xvgit()` function for external git operations and `is_linux_buildable()` predicate to filter platform-restricted projects.

## integrate.sh

Merges a feature branch into `main`. Usage: `ops/integrate.sh <branch-name>`. Verifies branch exists, checks working tree is clean, performs a `--no-ff` merge with appropriate commit identity, and prints the resulting HEAD SHA and diff summary.

## build.sh

Restores and builds all Linux-buildable projects in `src/`, `tests/`, and `samples/`. Usage: `ops/build.sh [--no-restore]`. Platform-restricted projects (those with `-windows`, `-android`, `-ios`, `-maccatalyst` in their TargetFramework) are skipped with a clear log line. Prints per-project pass/fail summary; exit 0 only if all buildable projects succeeded.

## test.sh

Runs all Linux-buildable test projects. Usage: `ops/test.sh`. Discovers test CSProjs under `tests/`, filters by platform buildability, runs `dotnet test` on each, and accumulates results. Prints per-project summary; exit 0 only if all tests pass.

## phase-status.sh

Prints orchestration status: current branch, HEAD SHA, recent commits, working tree diff, active phases table from `ORCHESTRATION.md`, and project count. Usage: `ops/phase-status.sh`. A read-only diagnostic tool.
