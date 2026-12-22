---
id: BL-416
title: Port fzf's track-blocked and input-hidden action gating in FzfActionDispatcher
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-372]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/IFzfDispatchState.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection/FzfSelection.Tracking.cs, Original/Fzf/Snip.Fzf.Session.UnitTests/Selection/FzfSelectionTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-416 — Port fzf's track-blocked and input-hidden action gating in FzfActionDispatcher

## Goal

`FzfActionDispatcher` gates actions as fzf 0.76.0's `doAction` does while the cursor is track-blocked and while the input section is hidden.

## Context

Found by BL-372 (selection, accept and abort actions). fzf 0.76.0 (`src/terminal.go`, MIT, ADR-0003) checks two things around every action, in the dispatcher rather than in any one action: (1) while track-blocked (a `reload` under `--id-nth` with tracking on, `FzfSelection.IsTrackBlocked`), only `toggle-track`, `toggle-track-current` and `untrack-current` run; `abort` and `cancel` unblock the cursor instead of ending the finder, and every other action is skipped; (2) with the input section hidden (`--no-input`, `hide-input`; BL-372's `IFzfInputSwitch`), fzf restores the query after each action, so typing leaves it alone (measured on the pinned fzf 0.76.0 under `script` in WSL, 2026-12-18: `--bind ctrl-x:hide-input`, ctrl-x, `c`, Enter prints `a` over `a b c`; `--print-query --bind ctrl-x:toggle-input`, ctrl-x, `c`, ctrl-x, Enter prints an empty query line then `a`), while `change-query` inside the same list as `show-input` still works. Needs a way for the dispatcher to read both states (for instance two members on `IFzfDispatchState`) and, for the unblock, a public `FzfSelection` member in Snip.Fzf.Session if none exists (add it to `touches` then). Measure the track-blocked case before pinning.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin that while track-blocked an ordinary action is skipped, `abort` and `cancel` unblock without ending the finder, and the three tracking actions run.
- [x] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin that with the input hidden a typed character leaves the query unchanged, matching the measurement above.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

Touches widened: `FzfSelection` had no public way to end the wait alone, so it gains `UnblockTrack`; the library CLAUDE.md records the rules. The new `IFzfDispatchState` members have defaults so the lanes beside this one keep compiling; BL-378 is told to implement them all. fzf also lets the results of commands started before the block through, hence `DispatchBackgroundResultAsync` (BL-382 calls it). Measured under `tmux` in WSL on the pinned 0.76.0; the cases are listed on `FzfActionGatingTests`.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 6e16ae3a b1b6bc79 0f01df1d.
- 2026-12-21: Doing -> Done. FzfActionDispatcher holds back actions during a tracked reload and undoes query changes while the input is hidden, as fzf 0.76.0 does
