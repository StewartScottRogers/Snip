---
id: BL-379
title: Add fzf's history to Snip.Fzf.Finder: --history, --history-size and the history actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-375]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/History, Original/Fzf/Snip.Fzf.Finder.UnitTests/History, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderEnding.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderEndingTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-379 — Add fzf's history to Snip.Fzf.Finder: --history, --history-size and the history actions

## Goal

`FzfHistory` reads and writes the `--history` file as fzf does, and implements `IFzfHistoryService` (BL-375) so `previous-history` and `next-history` walk it.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/core.go, src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure on a pseudo-terminal (ADR-0161). The Finder composes the Terminal, Session, Render, Actions, Process and Source parts and holds no rule of its own that a part could hold. Translate `src/history.go`: the file of one query per line, appended on accept, trimmed to `--history-size` (default 1000), a query that equals the last one not duplicated, the typed query kept while walking, a missing or unwritable file (fzf's messages and exit code, measured), and the path option checks of ADR-0144. The file system is an injected seam.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/History` pin reading, appending, trimming at the size, duplicate suppression, walking back and forward with a typed query, and an unwritable file, with the messages measured on the pinned fzf.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Threading.Channels` for the one event queue (key, resize, items arrived, matcher done, timer, preview done), `System.Threading.Tasks`, `TimeProvider` for every timer, `CancellationToken` throughout; the terminal, clock and process runner are injected, so units run with `ScriptedTerminal`, a manual `TimeProvider` and `ScriptedProcessRunner`. Hand-built: the loop and its redraw throttling are fzf's own behaviour.

- fzf 0.76.0 does not suppress duplicates: the same query twice leaves two lines (measured in WSL, 2026-12-21, and `src/history.go` has no such rule). The pinned fzf decides (ADR-0002), so the test pins that.
- `touches` gained `Loop/FzfFinderEnding.cs` and its test: a part had no way to tell an abort from a completed run before `become` starts.
- BL-471 has the rest of the option checks: the file opened while options are read, under `-f` too.
- The code is finished and pushed (6fe52d6b, e93d551f); every History member meets the gates. The one failing gate of the library is the branch coverage of `FzfFinderLoop.RunAsync` (83.33%), from a75f9d5a of BL-380, which holds that file: the await in its `finally` compiles to a rethrow branch no test reaches. Awaiting the restore as a task with `ConfigureAwaitOptions.SuppressThrowing`, then `StopPartsAsync`, then the task again has no such branch. Once it is fixed, run the second criterion and move this to Done.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: f262e694 62a432c8.
- 2026-12-22: Doing -> Blocked. Snip.Fzf.Finder.UnitLibrary fails the branch gate at FzfFinderLoop.RunAsync, BL-380's code in a file BL-380 holds; BL-380 clears it, and nothing of BL-379 is left but the re-check
- 2026-12-22: Blocked -> Doing. Criteria at claim: f262e694 62a432c8.
- 2026-12-22: Doing -> Done. BL-380 fixed the loop's branch gate in 2ace7c30. Re-checked at e4841652: finder build clean, 261 tests passed, 2 skipped, 0 failing members.
