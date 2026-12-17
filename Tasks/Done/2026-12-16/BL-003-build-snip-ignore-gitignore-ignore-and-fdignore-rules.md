---
id: BL-003
title: Build Snip.Ignore: .gitignore, .ignore and .fdignore rules
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-002]
touches: [Snip.Ignore.UnitLibrary, Snip.Ignore.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-003 — Build Snip.Ignore: .gitignore, .ignore and .fdignore rules

## Goal

Snip.Ignore decides whether a path is ignored, applying ignore files and hidden-file rules as fd and ripgrep do.

## Context

Shared layer (ADR-0004). Uses Snip.Globset. Reads files through an injected seam so units stay off the disk.

## Acceptance criteria

- [x] Applies `.gitignore`, `.ignore`, `.fdignore`, `.rgignore`, `.git/info/exclude` and parent-directory files with git's precedence and negation (`!`).
- [x] Hidden-file and `--no-ignore`-style switches are inputs, not globals.
- [x] Unit tests cover precedence, negation and nesting; Measure-CodeQuality.ps1 passes.

## Notes

- **Measured on ripgrep 15.1.0, not the pinned 16.0.0, and not on fd**, because this machine has neither pinned
  binary. `.fdignore` is applied as `.rgignore` was measured to be. BL-036 (interactive only) repeats the
  measurements.
- "git's precedence" holds among git's own files. Across kinds the upstream weighs the kind of file before nesting:
  a root `.ignore` beats a nested `.gitignore` (ADR-0011).
- Filed: BL-036 (re-measure), BL-037 (an unclosed `[` is literal in ripgrep's ignore files, but Snip.Globset rejects
  it, so for now that line is reported and dropped), BL-038 (find git's global excludes file).
- For BL-004: call `IgnoreDirectory.OpenRoot`, then `OpenChild` per directory and `IsSkipped` per entry. The search
  root itself is not tested, and symbolic links in it are not resolved.
- Done in one session without the `/feature` subagents, to keep the run's cost down.
- Measured: 72 Snip.Ignore tests pass; 100% line and branch coverage, worst complexity 10. The solution builds with
  no warnings and the fast tests pass. `dotnet format` reports only the import order in `CommandCatalogue.cs`, which
  BL-029 and BL-032 cover.
- Tests are platform-neutral: paths go through `Path.GetFullPath`, and the one disk test uses its own temporary directory.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 3d67e3aa 29f3eb8b adb99b44.
- 2026-12-16: Doing -> Done. Snip.Ignore applies ignore files, negation, parents and hidden-file rules; measured on ripgrep 15.1.0, the pinned 16.0.0 and fd await BL-036
