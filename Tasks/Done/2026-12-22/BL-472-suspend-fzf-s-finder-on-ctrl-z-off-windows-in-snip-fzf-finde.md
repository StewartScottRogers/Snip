---
id: BL-472
title: Suspend fzf's finder on ctrl-z off Windows in Snip.Fzf.Finder: give the terminal back, stop, redraw
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-428, BL-381, BL-382]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderScreen.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Suspend, Original/Fzf/Snip.Fzf.Finder.UnitTests/Suspend]
requirement: none
created: 2026-12-21
completed: 2026-12-22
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

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Suspend` with `ScriptedTerminal` and a fake signal pin: the bytes written before the signal and after it with and without `--height`, a zoomed finder zoomed again, the signal sent once and only after the terminal is restored, and the query, cursor and marks kept.
- [x] The part is attached by its `FzfFinderPart` attribute, and `ctrl-z` in a finder with `IsWindows` false reaches it.
- [x] A run of the real finder in WSL or on Linux, in an interactive shell under `script`, stops on `ctrl-z` and accepts after `fg`; the commands and their output are recorded under Notes.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-428.

From BL-381: `FzfFinderSession.LendTerminalAsync` pauses and resumes the screen as the context above describes (`FzfFinderScreen.PauseAsync`, `ResumeAsync`). It does not leave the zoom or clear the screen first.

`touches` widened (no task in Doing names them): `FzfFinderScreen.cs` for `ClearAsync`, which only it can do right, and the library's CLAUDE.md.

The Context above is wrong about `--height`: fzf 0.76.0 calls `Pause(t.fullscreen)`, so a `--height` finder does not enter the alternate screen as it pauses; it clears its lines and stays on the main screen (measured below). A finder zoomed before raises no `resize` when it zooms again (measured under tmux). A bare `kill -CONT` redraws too.

`SIGCONT` before the finder has the terminal back asks for nothing more; one after it takes the terminal again, for a stop that came late.

Run in WSL on 2026-12-22: `script -q -c "bash --norc --noprofile -i" log` (12 rows by 50 columns) with the keys fed on time: the finder on four candidates from a file, `a`, `ctrl-z`, `echo shell-$((1+1))`, `fg`, `l`, Enter, `echo rc=$?`. The pinned fzf and a host around `FzfFinder.RunAsync` (`dotnet host.dll [--height=5] < in`) gave the same each time, without `--height`, with `--height=5` and with it zoomed:

```
[1]+  Stopped                    ... host.dll --height=5 < in
S echo shell-$((1+1))
shell-2
S fg
... host.dll --height=5 < in
alpha one
S echo rc=$?
rc=0
```

Last bytes before the stop, the finder: `CR ESC[J ESC[?1000l ESC[?1002l ESC[?1006l ESC[?2004l ESC[?25h ESC[0m ESC[?1049l`; with `--height=5`, `CR ESC[J ESC[?2004l ESC[?25h`. After `fg`: `ESC[?1049h`, the modes, then the whole frame with the query `a`; with `--height=5` no `ESC[?1049h`. fzf writes the same in synchronized updates.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a282a984 1f2408b6 82808e40 62a432c8.
- 2026-12-22: Doing -> Done. ctrl-z stops the finder for the shell's job control on Linux and macOS, and fg draws it again with its query, cursor, marks and zoom, as fzf 0.76.0 does (run in WSL)
