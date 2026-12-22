---
id: BL-429
title: Port fzf's wait action in Snip.Fzf.Actions' dispatcher
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-416]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Registry, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitTests/Registry]
requirement: none
created: 2026-12-21
completed:
---
# BL-429 — Port fzf's wait action in Snip.Fzf.Actions' dispatcher

## Goal

`wait` holds back the rest of its action list while a search runs, and the held actions run on the new results, as in fzf 0.76.0.

## Context

Found by BL-375, which registers every other leftover action. `wait` is not an ordinary handler: fzf runs it in `doActions` (`src/terminal.go` at v0.76.0, MIT, ADR-0003; "The wait state machine", `blockWait`, `unblockWait`, `cancelWait`). It does nothing when no search is running or about to run (no `changed` flag, no new command, no search in progress, query unchanged in this list). Otherwise it stores the actions after it at every nesting level (`trigger` included) as pending and blocks: while blocked every action is dropped except `abort` and `cancel`, which end the wait and discard the pending actions instead of ending the finder; results of commands started before the block still run. The next final result unblocks it and the pending actions run. So `FzfActionDispatcher` keeps the state and needs to be told by the finder when a search starts and finishes (for instance through `IFzfDispatchState`). BL-416 adds the similar track-blocked gate to the same file first. Measure under `script` in WSL before pinning.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin, against measurements of the pinned fzf 0.76.0 noted in a comment: `wait` with no search running, `change-query(x)+wait+ACTION` running ACTION only after the results, a key pressed while blocked being dropped, `abort` and `cancel` while blocked ending only the wait, and `wait` inside a `trigger`ed list holding back the outer list.
- [ ] `FzfActionRegistry.BuiltIn()` or the dispatcher accepts `wait`, so no binding of it throws, pinned by a test.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

Found by BL-375.

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 4eef922b 6dfbdc1d 0f01df1d.
