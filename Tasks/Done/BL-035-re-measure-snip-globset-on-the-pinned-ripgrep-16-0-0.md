---
id: BL-035
title: Re-measure Snip.Globset on the pinned ripgrep 16.0.0
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-002]
touches: [Shared/Globset/Snip.Globset.UnitLibrary, Shared/Globset/Snip.Globset.UnitTests, Documentation/Planning/Decisions/ADR-0009-match-globs-with-a-hand-built-automaton.md]
lane: no
requirement: none
created: 2026-12-16
completed: 2026-12-21
---
# BL-035 — Re-measure Snip.Globset on the pinned ripgrep 16.0.0

## Goal

Snip.Globset's behaviour is confirmed against the pinned ripgrep 16.0.0, and corrected where it differs.

## Context

ADR-0009. BL-002 had no ripgrep 16.0.0 to measure: `Set-DifferentialEnvironment.ps1` found only 15.1.0, so
every detail the globset documentation leaves open was measured on 15.1.0. Fixtures of small files in a
temporary directory, listed with `rg --no-config --files --hidden --sort path` and `-g`, `--iglob` or
`--ignore-file`, show which paths a glob matches. The patterns to repeat are the data rows of `GlobTests` and
`GitignoreGlobTests`. `rg` always stops `*` at `/` and drops empty alternates, so it does not show
`GlobOptions.LiteralSeparator` off or `GlobOptions.EmptyAlternates` on.

## Acceptance criteria

- [x] `rg --version` of the binary measured says 16.0.0, recorded under Notes.
- [x] Every pattern in `GlobTests` and `GitignoreGlobTests` that `rg` can show was run on it, and each difference from 15.1.0 is listed under Notes.
- [x] Each difference is fixed in Snip.Globset with a unit test, and `Shared/Globset/Snip.Globset.UnitLibrary/CLAUDE.md` no longer calls the behaviour provisional.
- [x] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

- Interactive only: the pinned binary must be installed first. Remove `lane: no` once
  `Set-DifferentialEnvironment.ps1` reports ripgrep 16.0.0 as found.
- Measured 2026-12-21. The pinned binary says `ripgrep 16.0.0 (rev 669cb4c755)`; 15.1.0 (rev af60c2de9d) ran beside it. Both ran
  on Windows, and as the published Linux builds (SHA-256 checked) under WSL for the names Windows cannot hold.
- 204 of the 220 data rows can be shown by `rg` on Linux. The other 16 have an empty or absolute path, an empty or directory-only
  glob, the reserved name `.`, or an option `rg` never uses (LiteralSeparator off, EmptyAlternates on, BackslashEscapes off).
- Differences of 16.0.0 from 15.1.0, all now in `GlobRules.Ripgrep16` or `GitignoreGlob.IsBlank`:
  1. A `[...]` class never matches `/`: `a[/]x` and `a[!b]x` no longer match `a/x`, and `a[/]b` in an ignore file no longer matches `a/b`.
  2. A 101st nested `{` is the error `alternate groups nested too deeply` (15.1.0 took 249, then failed in its regex engine).
  3. `-g /` and `-g !` add no rule, so alone they list every file; in 15.1.0 they listed none.
- One test was wrong on both versions: `[a-c-z]` is `[a-z]`, not `a-c`, `-` and `z`. Fixed for every caller; fd 10.5.2 and bat 0.27.0 read it so too.
- fd 10.5.2 and bat 0.27.0 follow 15.1.0 on differences 1 and 2, so the 16.0.0 rules are chosen by the caller and are not the default.
- Afterwards 4,000 random globs through `-g`, `--iglob` and `--ignore-file` gave no difference between Snip.Globset and either version.
- `touches` gained ADR-0009, whose text called the behaviour provisional.

## Log

- 2026-12-16: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: d74f28a4 9e25888a da32a8dc c83c5726.
- 2026-12-21: Doing -> Done. Snip.Globset matches the pinned ripgrep 16.0.0 under GlobRules.Ripgrep16, and fd 10.5.2 and bat 0.27.0 by default.
