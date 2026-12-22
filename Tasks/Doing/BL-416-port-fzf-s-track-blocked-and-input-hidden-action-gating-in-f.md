---
id: BL-416
title: Port fzf's track-blocked and input-hidden action gating in FzfActionDispatcher
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-372]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/IFzfDispatchState.cs, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap]
requirement: none
created: 2026-12-18
completed:
---
# BL-416 — Port fzf's track-blocked and input-hidden action gating in FzfActionDispatcher

## Goal

`FzfActionDispatcher` gates actions as fzf 0.76.0's `doAction` does while the cursor is track-blocked and while the input section is hidden.

## Context

Found by BL-372 (selection, accept and abort actions). fzf 0.76.0 (`src/terminal.go`, MIT, ADR-0003) checks two things around every action, in the dispatcher rather than in any one action: (1) while track-blocked (a `reload` under `--id-nth` with tracking on, `FzfSelection.IsTrackBlocked`), only `toggle-track`, `toggle-track-current` and `untrack-current` run; `abort` and `cancel` unblock the cursor instead of ending the finder, and every other action is skipped; (2) with the input section hidden (`--no-input`, `hide-input`; BL-372's `IFzfInputSwitch`), fzf restores the query after each action, so typing leaves it alone (measured on the pinned fzf 0.76.0 under `script` in WSL, 2026-12-18: `--bind ctrl-x:hide-input`, ctrl-x, `c`, Enter prints `a` over `a b c`; `--print-query --bind ctrl-x:toggle-input`, ctrl-x, `c`, ctrl-x, Enter prints an empty query line then `a`), while `change-query` inside the same list as `show-input` still works. Needs a way for the dispatcher to read both states (for instance two members on `IFzfDispatchState`) and, for the unblock, a public `FzfSelection` member in Snip.Fzf.Session if none exists (add it to `touches` then). Measure the track-blocked case before pinning.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin that while track-blocked an ordinary action is skipped, `abort` and `cancel` unblock without ending the finder, and the three tracking actions run.
- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin that with the input hidden a typed character leaves the query unchanged, matching the measurement above.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 6e16ae3a b1b6bc79 0f01df1d.
