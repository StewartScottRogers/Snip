---
id: BL-524
title: Accept fzf's --no-listen-unsafe in Snip.Fzf.Options
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-383]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderMode.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-524 — Accept fzf's --no-listen-unsafe in Snip.Fzf.Options

## Goal

`--no-listen-unsafe` is accepted and takes back an earlier `--listen` or `--listen-unsafe`, as in fzf.

## Context

Measured on fzf 0.76.0 (2026-12-22): `fzf -f a --listen-unsafe --no-listen-unsafe` prints the match and exits 0; `snip fuzzy -f a --no-listen-unsafe` answers `unknown option: --no-listen-unsafe`, exit 2. fzf's `src/options.go` treats it as `--no-listen`. `FzfOptionTable` lists only `no-listen`, and `FzfFinderMode.AsksToListen` looks for that name.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a negation of an option that snip refuses anyway. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A test in `Snip.Fzf.Options.UnitTests` and one in `FzfFinderModeTests` show that `--listen --no-listen-unsafe` is accepted and the finder runs.
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary,Snip.Fzf.UnitLibrary` passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): a negation of an option that snip refuses anyway.
