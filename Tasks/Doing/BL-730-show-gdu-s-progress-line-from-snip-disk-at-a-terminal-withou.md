---
id: BL-730
title: Show gdu's progress line from snip disk at a terminal without -p
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-308]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-730 — Show gdu's progress line from snip disk at a terminal without -p

## Goal

At a terminal without `-p`, `snip disk` shows gdu's progress line while it scans or imports, and blanks it before the listing, as gdu 6.0.0 does.

## Context

Found by BL-308 (ADR-0294). gdu's `internal/stdout/stdout.go` (MIT) shows progress when standard output is a terminal and `-p` is not given, for listings (`-n`, `-s`, `-t`, `--depth`), also with `-c`. Measured on a pseudo-terminal: even a scan too short for a progress line writes `\r`, 100 spaces and `\r` before the listing (`clearProgress`); `-f` writes `\r` + 40 spaces + `\r ⠇ Reading analysis from file...` and then `\r` + 40 spaces + `\r`. `-d` writes none. `-u` changes the spinner's characters. Measure `-o` and `-r`. snip writes nothing of this today.

## Acceptance criteria

- [ ] A unit test pins the bytes `snip disk -n t` writes to a terminal for a scan too short for a progress line, and that `-np` and a pipe get none of them.
- [ ] A unit test with an injected clock pins one progress line of a longer scan, coloured and with `-c`, as measured from gdu.
- [ ] A unit test pins what `-n -f` writes to a terminal.
- [ ] `GduTerminalDifferentialTests` compares `-n t` on a pseudo-terminal, and `snip --ai-help` no longer says that the progress line is not shown.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 75a021f0 977fbc4a 8277cd4d 21ed2be9.
