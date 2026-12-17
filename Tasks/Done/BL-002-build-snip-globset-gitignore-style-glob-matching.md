---
id: BL-002
title: Build Snip.Globset: gitignore-style glob matching
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Globset.UnitLibrary, Snip.Globset.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-002 — Build Snip.Globset: gitignore-style glob matching

## Goal

Snip.Globset matches paths against gitignore-style globs and globsets, as fd and ripgrep use them.

## Context

Shared layer (ADR-0004), built first and then kept stable. Over the BCL only; reference behaviour is ripgrep's globset crate (ripgrep 16.0.0). Note ADR-0003 before reading ripgrep source.

## Acceptance criteria

- [x] Public API matches one glob or a set of globs against a relative path, with `*`, `**`, `?`, `[...]`, `{a,b}`, and case-insensitive mode.
- [x] Unit tests cover each syntax element and its gitignore edge cases (leading `/`, trailing `/`, `**/` prefix).
- [x] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

- **Measured on ripgrep 15.1.0, not the pinned 16.0.0.** The lane had no 16.0.0 binary, and its request to look
  up the published release was denied. The behaviour the globset documentation leaves open is provisional; the
  follow-up task "Re-measure Snip.Globset on the pinned ripgrep 16.0.0" repeats it. It is interactive only,
  because someone must install that release first.
- ripgrep's licence is not recorded yet (BL-019), so its source was not read (ADR-0003).
- Design (ADR-0009): `Glob`, `GlobSet` and `GitignoreGlob` over a hand-built automaton on UTF-8 bytes.
- For BL-003: `GitignoreGlob` takes one pattern without blank lines, comments, `!` or trailing blanks, and
  matches the named path only, so the reader must skip what is below an ignored directory.
- The plan, tests, implementation and review were done in one session, without the `/feature` subagents, to
  keep the run's cost down.
- `dotnet format --verify-no-changes` reports one import-order error in `CommandCatalogue.cs`, which was there
  before this task and is not its file; the Globset files are clean.
- Measured: 212 Globset tests pass; 100% line and branch coverage, worst complexity 10. The solution builds
  with no warnings and the fast tests pass. The tests use no file system, so they do not depend on the platform.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: b0080c23 54f57c45 c83c5726.
- 2026-12-16: Doing -> Done. Snip.Globset matches globs, globsets and gitignore patterns; details measured on ripgrep 15.1.0 await the pinned 16.0.0
