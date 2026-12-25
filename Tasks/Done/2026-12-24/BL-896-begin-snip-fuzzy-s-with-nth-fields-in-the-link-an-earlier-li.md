---
id: BL-896
title: Begin snip fuzzy's --with-nth fields in the link an earlier line left open as fzf does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-442]
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-896 — Begin snip fuzzy's --with-nth fields in the link an earlier line left open as fzf does

## Goal

With `--ansi` and `--with-nth`, `snip fuzzy` matches and ranks a line that follows an unclosed link as fzf 0.76.0 does.

## Context

Found by BL-714. fzf's colour state holds the open link, and is written before each field of a line of two or more fields. It ends in `ESC ]8;; ESC`, so a field that begins with `\` loses it: the two are read as the end of the link. `FzfAnsiState` holds no link until BL-442.

Measured with the pinned fzf: for the lines `ESC ]8;;u BEL k`, `k`, `\ nob` and `yb` with U+0301 after it, `fzf --ansi -f b --with-nth={2}-{1}` prints `\ nob` first, and `snip fuzzy` prints the `yb` line first. Without the open link both print the `yb` line first. In a comparison of 3,000 random lines this was the only difference left under `--with-nth`, in order alone.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the order of matches after a link left open by an earlier line shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A test in `Snip.Fzf.Filter.UnitTests` pins the order above.
- `Measure-CodeQuality.ps1` on every changed library passes every gate.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the order of matches after a link left open by an earlier line shows it.
