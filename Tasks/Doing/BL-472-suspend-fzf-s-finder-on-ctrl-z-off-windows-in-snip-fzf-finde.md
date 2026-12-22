---
id: BL-472
title: Suspend fzf's finder on ctrl-z off Windows in Snip.Fzf.Finder: give the terminal back, stop, redraw
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-428, BL-381, BL-382]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Suspend, Original/Fzf/Snip.Fzf.Finder.UnitTests/Suspend]
requirement: none
created: 2026-12-21
completed:
---
# BL-472 — Suspend fzf's finder on ctrl-z off Windows in Snip.Fzf.Finder: give the terminal back, stop, redraw

## Goal

`ctrl-z` in the finder on Linux and macOS stops it for the shell's job control, and `fg` brings it back drawn, as fzf 0.76.0 does.

## Context

BL-428 added the action (`sigstop`) and its service, `IFzfSuspension` in Snip.Fzf.Actions `Suspend/`. No finder part provides the service, so `ctrl-z` ends the session with `InvalidOperationException` until this lands; BL-383 waits for it. Write one `FzfFinderPart` in the finder's `Suspend/` folder over `FzfFinderSession.LendTerminalAsync` and the screen code of BL-381, with the signal behind an injected seam. fzf is MIT (ADR-0003): `case actSigStop` in `src/terminal.go`, `notifyStop` in `src/terminal_unix.go`, `Pause` and `Resume` in `src/tui/light.go`, all at v0.76.0.

- fzf leaves the zoom, clears the screen, restores the terminal and sends `SIGTSTP` to its process group (`kill(-pgid)`), not `SIGSTOP`. The base class library has no `kill`; use a P/Invoke to libc, as the other Unix edges of the port do.
- Without `--height` it leaves the alternate screen; with `--height` it enters the alternate screen as it pauses and leaves it as it resumes.
- fzf also redraws on `SIGCONT` itself (`notifyOnCont`), because the stop can arrive after the redraw was asked for.
- Measured in an interactive bash under `script` (WSL, 2026-12-21), with and without `--height=5` and zoomed: `[1]+  Stopped`, the shell takes commands, `fg` draws the finder again with its query, typing goes on and Enter accepts with exit code 0. A finder zoomed before is zoomed again.
- When testing the real signal, stop only a process the test started.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Suspend` with `ScriptedTerminal` and a fake signal pin: the bytes written before the signal and after it with and without `--height`, a zoomed finder zoomed again, the signal sent once and only after the terminal is restored, and the query, cursor and marks kept.
- [ ] The part is attached by its `FzfFinderPart` attribute, and `ctrl-z` in a finder with `IsWindows` false reaches it.
- [ ] A run of the real finder in WSL or on Linux, in an interactive shell under `script`, stops on `ctrl-z` and accepts after `fg`; the commands and their output are recorded under Notes.
- [ ] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-428.

From BL-381: `FzfFinderSession.LendTerminalAsync` pauses and resumes the screen as the context above describes (`FzfFinderScreen.PauseAsync`, `ResumeAsync`). It does not leave the zoom or clear the screen first.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a282a984 1f2408b6 82808e40 62a432c8.
