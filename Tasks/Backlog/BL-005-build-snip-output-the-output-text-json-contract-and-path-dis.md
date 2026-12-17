---
id: BL-005
title: Build Snip.Output: the --output text|json contract and path display
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Output.UnitLibrary, Snip.Output.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-005 — Build Snip.Output: the --output text|json contract and path display

## Goal

Snip.Output gives every port one way to write text or JSON results, colours, and paths.

## Context

System.Text.Json with source generation (AOT). Upstream-exact output stays the default (ADR-0002); JSON is an extension where the upstream has none.

## Acceptance criteria

- [x] Writers for text and JSON lines, colour on/off decision from options and environment (NO_COLOR, terminal detection injected).
- [ ] Path display matches fd's rules for relative paths and separators on Windows and Unix.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

- Done and committed in `feat(output): ...` (writers, `--output` parsing, colour decision) with ADR-0006. `Snip.Output.UnitTests`: 21 passed; Measure-CodeQuality.ps1 for Snip.Output.UnitLibrary: 100% line, 100% branch, 0 failing members.
- Left: path display only (criterion 2), then run Measure-CodeQuality.ps1 again for criterion 3, which is unticked because the path code is still to come. Also replace the "not built yet" line in the library's CLAUDE.md.
- Why it waits: fd 10.5.2 is not installed on this machine (`Set-DifferentialEnvironment.ps1` reports it missing), a lane's `gh release view` for it was denied, and fd's licence is not recorded yet, so its source may not be read. fd's path rules were therefore neither measured nor written. BL-001 records the licence and the behaviour measured from the real binary in `Documentation/Product/Upstreams/Fd.md`.
- To measure if Fd.md does not cover it, on Windows and Unix: the prefix with no search path; with `.`, `./`, `sub`, `sub/`, `..` and an absolute path; `-a`; `--strip-cwd-prefix` in each mode; `-0` and `-x` (whether `./` is added); `--path-separator`; the trailing separator on directories.
- Filed BL-028 (environment and terminal detection in SnipInvocation; BL-010 now waits on it) and BL-029 (using order in CommandCatalogue.cs fails `dotnet format`; not from this task). BL-008 now waits on this task because it prints paths with this path display.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 37816ed1 9301e998 c73dfc7b.
- 2026-12-16: Doing -> Backlog. Waits on BL-001, which measures fd 10.5.2 and records its licence; only path display is left, the writers and colour decision are done and committed
