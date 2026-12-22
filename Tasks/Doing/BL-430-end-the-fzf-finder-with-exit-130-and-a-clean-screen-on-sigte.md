---
id: BL-430
title: End the fzf finder with exit 130 and a clean screen on SIGTERM and SIGHUP
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Signals, Original/Fzf/Snip.Fzf.Finder.UnitTests/Signals, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform/ProcessExitWatch.cs]
requirement: none
created: 2026-12-21
completed:
---
# BL-430 — End the fzf finder with exit 130 and a clean screen on SIGTERM and SIGHUP

## Goal

While the finder is open, SIGTERM and SIGHUP end it as fzf does: the screen is left clean, the terminal's mode restored and the exit code 130, instead of the process dying by the signal.

## Context

fzf's `src/terminal.go` (v0.76.0, MIT) answers an interrupt, SIGTERM and SIGHUP with `reqQuit`, which leaves the alternate screen and exits 130, except an interrupt while a command runs. `ProcessExitWatch` in `Snip.Fzf.Terminal` (BL-353, ADR-0169) restores only the terminal's mode and lets the signal end the process (143 on Linux for SIGTERM), so the alternate screen and mouse modes stay on. Give the finder a way to be told of the signal, cancel its default action, and end through its normal exit path. Measure the pinned fzf under `script` in WSL, as ADR-0161 describes, before pinning.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Signals` pin, with a fake signal source: SIGTERM, SIGHUP and an interrupt end the finder with 130 and the bytes that leave the screen, and an interrupt while a command runs does not end it.
- [ ] The task log holds what the pinned fzf 0.76.0 and `snip fuzzy` exit with, and the last bytes each writes, on SIGTERM on Linux.
- [ ] `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary,Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

Taken before BL-383, which may only put the finder in front of users once a signal leaves the terminal clean.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3262a84c 86c04b57 05ff8d76.
