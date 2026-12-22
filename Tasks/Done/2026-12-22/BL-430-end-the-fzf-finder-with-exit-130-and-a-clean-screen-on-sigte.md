---
id: BL-430
title: End the fzf finder with exit 130 and a clean screen on SIGTERM and SIGHUP
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfWaitedProcesses.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSession.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Execution/FzfWaitedCommand.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Settings/FzfInfoCommand.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Signals, Original/Fzf/Snip.Fzf.Finder.UnitTests/Signals, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform/ProcessExitWatch.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-430 — End the fzf finder with exit 130 and a clean screen on SIGTERM and SIGHUP

## Goal

While the finder is open, SIGTERM and SIGHUP end it as fzf does: the screen is left clean, the terminal's mode restored and the exit code 130, instead of the process dying by the signal.

## Context

fzf's `src/terminal.go` (v0.76.0, MIT) answers an interrupt, SIGTERM and SIGHUP with `reqQuit`, which leaves the alternate screen and exits 130, except an interrupt while a command runs. `ProcessExitWatch` in `Snip.Fzf.Terminal` (BL-353, ADR-0169) restores only the terminal's mode and lets the signal end the process (143 on Linux for SIGTERM), so the alternate screen and mouse modes stay on. Give the finder a way to be told of the signal, cancel its default action, and end through its normal exit path. Measure the pinned fzf under `script` in WSL, as ADR-0161 describes, before pinning.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Signals` pin, with a fake signal source: SIGTERM, SIGHUP and an interrupt end the finder with 130 and the bytes that leave the screen, and an interrupt while a command runs does not end it.
- [x] The task log holds what the pinned fzf 0.76.0 and `snip fuzzy` exit with, and the last bytes each writes, on SIGTERM on Linux.
- [x] `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary,Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

Taken before BL-383, which may only put the finder in front of users once a signal leaves the terminal clean.

`touches` widened (no task in Doing names them): the interrupt exception needs to know that a command runs, so `Loop/FzfWaitedProcesses.cs` counts them, and `FzfFinderSession.cs`, `Execution/FzfWaitedCommand.cs` and `Settings/FzfInfoCommand.cs` run theirs through it; the library's CLAUDE.md describes it.

Measured in WSL on 2026-12-22 under `script -q -c "sh run.sh" log`, 10 rows by 40 columns, with `kill -TERM PID` one second after the first frame and Enter sent later; the pinned fzf 0.76.0, and a host around `FzfFinder.RunAsync` with the real terminal and signals (`snip fuzzy` does not start the finder before BL-383):

| Signal | fzf | Snip's finder | `stty -g` after |
|---|---|---|---|
| TERM, HUP, INT, full screen | 130 | 130 | as before |
| TERM, `--height=5` | 130 | 130 | as before |
| TERM while `execute(./slow)` runs | 130 after the command | 130 after the command | as before |
| INT while `execute` or `execute-silent` runs | goes on, Enter accepts: 0 | the same | as before |
| TERM while the preview runs | 130 at once | 130 at once | as before |

Last bytes, full screen: fzf `ESC[?1049l ESC[?1000l ESC[?1002l ESC[?1006l ESC[?2004l ESC[?25h`, the modes inside a synchronized update; Snip the same bytes with `ESC[0m` first and no synchronized update. With `--height=5` both end `ESC[4A CR`, `ESC[J ESC[?2004l ESC[?25h`.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3262a84c 86c04b57 05ff8d76.
- 2026-12-22: Doing -> Done. SIGTERM, SIGHUP and SIGINT end a shown finder with 130, a clean screen and the terminal's mode restored, as the pinned fzf does in WSL
