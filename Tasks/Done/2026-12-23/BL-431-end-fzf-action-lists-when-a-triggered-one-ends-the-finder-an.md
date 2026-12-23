---
id: BL-431
title: End fzf action lists when a triggered one ends the finder, and give finished bg-transforms a round
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-373]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Transform/FzfTriggerAction.cs, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitTests/Transform/FzfTriggerActionTests.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-431 — End fzf action lists when a triggered one ends the finder, and give finished bg-transforms a round

## Goal

A list triggered by `trigger(KEYS)` that ends the finder also ends the lists around it, and the output of a finished `bg-transform*` runs as a dispatcher round that raises `change`, `backward-eof` and `multi`.

## Context

Found by BL-373. fzf is MIT (ADR-0003). Its `doActions` (`src/terminal.go`, v0.76.0) stops after any action once a request ended the finder (`looping` is false). Measured on the pinned fzf 0.76.0 (WSL, tmux, 2026-12-21, input `a x`, `b y`, `c z`, `--print-query`, F1):

- `f1:trigger(f2)+put(zz),f2:accept` prints an empty query and `a x`: `put(zz)` does not run.
- `f1:trigger(f2,f3),f2:accept,f3:put(zz)+put(yy)` prints the query `zz` and `a x`: each later trigger still runs its first action, and only that one.

`FzfActionDispatcher.TriggerAsync` drops the `Stop` of the lists it runs, and its doc comment says that is fzf's behaviour; `FzfTriggerAction` therefore always continues.

Separately, `FzfBackgroundTransforms.ApplyAsync` runs a finished transform's output, but the dispatcher starts rounds only from triggers. In fzf the output runs in the event loop, so `bg-transform(echo 'change-query(a)')` raises `change` (measured: the bound `execute-silent` logs it). The dispatcher needs a round over a given piece of work, which the finder (BL-378, BL-382) uses for each entry of `FzfBackgroundTransforms.Finished`.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests` pin both `trigger` measurements above, the round ending as `Stopped`.
- [x] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin that a finished `bg-transform` that changes the query, run as a round, raises `change`.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

- 2026-12-22: Measured again on the pinned fzf 0.76.0 (Linux, `script`), also with nested triggers, `wait`, `transform` and `bg-transform`; the results are in the tests. `trigger(ctrl-z)+put(zz)` makes fzf crash (`fatal error: sync: unlock of unlocked mutex`, exit 2); Snip suspends and skips the rest of the list.
- The round for a finished `bg-transform` was already there: `DispatchBackgroundResultAsync` (BL-416), which the finder uses. This task only adds the test with a real `bg-transform`.
- BL-611 and BL-612 stay open: this change settles neither. What `snip fuzzy` prints after a later trigger changed the query waits for BL-611.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 5d933e62 84a3d67f 0f01df1d.
- 2026-12-22: Doing -> Done. Delivered: trigger ends the lists around it as fzf does, and tests pin the round of a finished bg-transform. Affected fast tests and the Snip.Fzf.Actions quality gates pass.
