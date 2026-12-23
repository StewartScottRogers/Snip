---
id: BL-599
title: Run the first change, backward-eof and multi action after an action ends fzf's finder
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-431]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Registry/FzfActionResult.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderQuery.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-22
completed:
---
# BL-599 — Run the first change, backward-eof and multi action after an action ends fzf's finder

## Goal

When an action ends the finder (`accept`, `print-query` and the like), the round still cuts and compares the query and marks, and the first action, and only the first, of each bound `change`, `backward-eof` and `multi` runs before the finder prints, as in fzf 0.76.0.

## Context

Found by BL-413. fzf is MIT (ADR-0003). In its `Loop` (`src/terminal.go`, v0.76.0) `doActions` returns true after an action that ends the finder and only stops its own list, so the lists of the events that follow each run one action. fzf then prints the query, marks and `print(...)` lines as they are after the round. Measured on the pinned fzf 0.76.0 (Linux, `script`, 2026-12-22, input `cherry`, `apple`, `--print-query --disabled`, Ctrl-X):

- `ctrl-x:put(x)+accept,change:put(!)+print(changed)` prints `x!` and `cherry`.
- `ctrl-x:put(x)+accept,change:print(changed)+put(!)` prints `x`, `changed` and `cherry`.
- `-m`, `ctrl-x:toggle+accept,multi:put(m)` prints `m` and `cherry`.

`FzfActionDispatcher` returns `Stopped` at once, and `FzfExitRequest` holds the query and items of the moment the action ran, so by its code Snip prints `x`, `x` and an empty query (not run). The doc comment of `FzfActionResult.Stop` says fzf skips those events: correct it. `FzfFinderQuery.RequestExit` cuts the query to 1,000 runes at the exit for the same reason and can go once the round goes on. BL-431 changes the same dispatcher first.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin the three measurements above.
- [ ] `dotnet test` of `Snip.Fzf.Actions.UnitTests` and `Snip.Fzf.Finder.UnitTests` with `--filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
