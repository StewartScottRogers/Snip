---
id: BL-611
title: Run the first change, backward-eof and multi action after an action ends fzf's finder
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-431]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Registry/FzfActionResult.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderQuery.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-611 — Run the first change, backward-eof and multi action after an action ends fzf's finder

## Goal

When an action ends the finder (`accept`, `print-query` and the like), the round still cuts and compares the query and marks, and the first action, and only the first, of each bound `change`, `backward-eof` and `multi` runs before the finder prints, as in fzf 0.76.0.

## Context

Found by BL-413. fzf is MIT (ADR-0003). In its `Loop` (`src/terminal.go`, v0.76.0) `doActions` returns true after an action that ends the finder and only stops its own list, so the lists of the events that follow each run one action. fzf then prints the query, marks and `print(...)` lines as they are after the round. Measured on the pinned fzf 0.76.0 (Linux, `script`, 2026-12-22, input `cherry`, `apple`, `--print-query --disabled`, Ctrl-X):

- `ctrl-x:put(x)+accept,change:put(!)+print(changed)` prints `x!` and `cherry`.
- `ctrl-x:put(x)+accept,change:print(changed)+put(!)` prints `x`, `changed` and `cherry`.
- `-m`, `ctrl-x:toggle+accept,multi:put(m)` prints `m` and `cherry`.

`FzfActionDispatcher` returns `Stopped` at once, and `FzfExitRequest` holds the query and items of the moment the action ran, so by its code Snip prints `x`, `x` and an empty query (not run). The doc comment of `FzfActionResult.Stop` says fzf skips those events: correct it. `FzfFinderQuery.RequestExit` cuts the query to 1,000 runes at the exit for the same reason and can go once the round goes on. BL-431 changes the same dispatcher first.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- 2026-12-22 (BL-431): `FzfActionDispatcher` now ends every list of a stopped round after its first action (`stoppedInRound`), so this task only has to let `RunRoundAsync` and `RaiseFollowingEventsAsync` go on after a stop. The same early return follows the actions `wait` held back: by fzf's source the key that raised the round then still runs its first action (not measured).
- The suspend action (`ctrl-z` off Windows) also returns `Stop` without ending the finder, and there fzf's `doAction` returns false and the round raises nothing: keep it apart from the actions that end the finder.
- Also pin the query printed for `ctrl-x:trigger(f2,f3),f2:accept,f3:put(zz)+put(yy)` with `--print-query`: fzf prints `zz` (measured 2026-12-22). The dispatcher runs `put(zz)`, but `FzfExitRequest` still holds the query of the moment `accept` ran, so by its code `snip fuzzy` prints an empty query (not run).

Closed by BL-928 without building it, by the rule of ADR-0395: only an accepting key that also changes the query, together with a binding on that change, shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin the three measurements above.
- `dotnet test` of `Snip.Fzf.Actions.UnitTests` and `Snip.Fzf.Finder.UnitTests` with `--filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only an accepting key that also changes the query, together with a binding on that change, shows it.
