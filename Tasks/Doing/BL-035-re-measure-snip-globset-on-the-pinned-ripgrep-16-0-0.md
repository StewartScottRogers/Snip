---
id: BL-035
title: Re-measure Snip.Globset on the pinned ripgrep 16.0.0
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-002]
touches: [Shared/Globset/Snip.Globset.UnitLibrary, Shared/Globset/Snip.Globset.UnitTests]
lane: no
requirement: none
created: 2026-12-16
completed:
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

- [ ] `rg --version` of the binary measured says 16.0.0, recorded under Notes.
- [ ] Every pattern in `GlobTests` and `GitignoreGlobTests` that `rg` can show was run on it, and each difference from 15.1.0 is listed under Notes.
- [ ] Each difference is fixed in Snip.Globset with a unit test, and `Shared/Globset/Snip.Globset.UnitLibrary/CLAUDE.md` no longer calls the behaviour provisional.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

- Interactive only: the pinned binary must be installed first. Remove `lane: no` once
  `Set-DifferentialEnvironment.ps1` reports ripgrep 16.0.0 as found.

## Log

- 2026-12-16: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: d74f28a4 9e25888a da32a8dc c83c5726.
