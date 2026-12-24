---
id: BL-783
title: Keep the cursor's row in snip fuzzy when a tracked reload does not find its item
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection, Original/Fzf/Snip.Fzf.Session.UnitTests/Selection, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-23
completed:
---
# BL-783 — Keep the cursor's row in snip fuzzy when a tracked reload does not find its item

## Goal

When the item a tracked reload waits for is not in the new list, the cursor of `snip fuzzy` stays on its row, as in fzf 0.76.0, also when the old list became empty meanwhile.

## Context

Measured on Linux under `script`, 2026-12-23, input `a b c d e` one a line, `--track --id-nth .. --no-sort`, Up twice (on `c`), then a key bound to `change-query(z)+reload(sleep 1; printf "zx\ncz\nzc\n")`, Enter three seconds later: fzf prints `zc` (row 3), `snip fuzzy` prints `zx` (row 1). The same with `reload-sync`. Read from the code, not proved: `FzfSelection.ApplyResults` keeps the cursor within the empty list of `z` at once, while fzf only does so when it draws the list, which it does not do while the cursor waits for its item.

## Acceptance criteria

- [ ] A test in `Snip.Fzf.Finder.UnitTests/Loop` pins the measurement above for `reload` and `reload-sync`.
- [ ] The fast tests of `Snip.Fzf.Session.UnitTests` and `Snip.Fzf.Finder.UnitTests` are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary` passes every gate.

## Notes

Found by BL-781.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
