---
id: BL-754
title: Print each match of snip fuzzy -f --no-sort as it is read
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-523]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterCandidates.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilter.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-754 — Print each match of snip fuzzy -f --no-sort as it is read

## Goal

`snip fuzzy -f QUERY --no-sort`, without `--tac` or `--sync`, prints each match as soon as its line has been read, as fzf does.

## Context

Found by BL-523. fzf 0.76.0 has a streaming filter for exactly these options (`streamingFilter` in `src/core.go`, MIT). Measured on Linux on
2026-12-23: with `--bind 'start:reload:echo x1; exec sleep 6'`, piped to a reader of one line, fzf gives `x1` at once and snip only after the
command has ended. So snip never prints anything for an input that never ends, and keeps all of it in memory. `FzfFilterMode` reads
everything first, standard input too (read in the code, not measured). `IFzfProcessRunner` can already hand on a command's output as it
arrives (`FzfOutputMode.Stream`).

## Acceptance criteria

- [ ] A test in `FzfFilterModeTests` sees a match printed while standard input is still open, and one while the `start:reload` command still runs.
- [ ] Without `--no-sort`, or with `--tac` or `--sync`, the output is what it was, and the fzf differential tests pass.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary,Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 561c0891 21458eb0 776eb715.
