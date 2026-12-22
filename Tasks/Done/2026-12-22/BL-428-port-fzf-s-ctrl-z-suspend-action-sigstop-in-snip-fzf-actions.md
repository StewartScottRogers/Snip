---
id: BL-428
title: Port fzf's ctrl-z suspend action (sigstop) in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-375]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Suspend, Original/Fzf/Snip.Fzf.Actions.UnitTests/Suspend, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfInternalActionNames.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-21
completed: 2026-12-21
---
# BL-428 — Port fzf's ctrl-z suspend action (sigstop) in Snip.Fzf.Actions

## Goal

`ctrl-z` off Windows asks the finder to suspend, as fzf 0.76.0 does with `SIGSTOP`.

## Context

Found by BL-375: `FzfDefaultKeymap` binds `ctrl-z` to `FzfInternalActionNames.SignalStop` (`sigstop`) off Windows, and no group registers it, so pressing `ctrl-z` would throw in `FzfActionDispatcher`. It is not a `--bind` name, so the coverage test of BL-377 does not see it. fzf 0.76.0 (`src/terminal.go`, MIT, ADR-0003, `case actSigStop`): leaves the zoom, clears, pauses the screen, stops its own process, redraws on resume (`reqReinit`), and returns false, so the rest of the list is skipped. Add a group in `Suspend/` whose service interface the finder implements (BL-381 suspends the screen for `execute` already). The signal itself is the finder's and is not sent here.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Actions.UnitTests/Suspend` pin that `sigstop` is registered by `FzfActionRegistry.BuiltIn()`, asks its service to suspend once and returns `FzfActionResult.Stop`, and that `ctrl-z` reaches it through the keymap off Windows and has no binding on Windows.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

Found by BL-375. The finder task that implements the service should be named here when it is known.

- BL-472 gives the finder the service (`IFzfSuspension`), over the screen code of BL-381, which had not landed; BL-383 depends on it.
- fzf sends SIGTSTP to its process group, not SIGSTOP (`notifyStop` in `src/terminal_unix.go`); `FzfInternalActionNames` said otherwise and is corrected, so `touches` gained it and the library's CLAUDE.md.

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: ecffb255 0f01df1d.
- 2026-12-21: Doing -> Done. ctrl-z off Windows asks the finder to suspend through IFzfSuspension; BL-472 implements it in the finder
