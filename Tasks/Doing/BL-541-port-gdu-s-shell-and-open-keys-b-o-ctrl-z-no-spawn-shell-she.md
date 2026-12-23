---
id: BL-541
title: Port gdu's shell and open keys (b, o, Ctrl+Z, --no-spawn-shell, --shell, --change-cwd) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Launching, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Launching, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-541 — Port gdu's shell and open keys (b, o, Ctrl+Z, --no-spawn-shell, --shell, --change-cwd) into snip disk's terminal UI

## Goal

b runs a shell in the current directory, o opens the item in its program and Ctrl+Z suspends off Windows, as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Children start through a seam, with their arguments as a list and never through a shell line.

## Acceptance criteria

- [ ] Tests pin the program, arguments and working directory of b and o per platform, the messages of --no-spawn-shell and of a failed start, and that --change-cwd is no longer refused.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f7247233 96de3cbe.
