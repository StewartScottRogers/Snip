---
id: BL-853
title: Name the system call gdu names for a scan root with a name too long for Windows in snip disk
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/GoErrorText.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/GoErrorTextTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-853 — Name the system call gdu names for a scan root with a name too long for Windows in snip disk

## Goal

`snip disk` gives gdu 6.0.0's error for a scan root whose name is longer than a file system takes.

## Context

Found by BL-671. On Windows, a root of 300 letters gives `Error: CreateFile PATH: The filename, directory name, or volume label syntax is incorrect.` in gdu 6.0.0 and `Error: GetFileAttributesEx PATH: ...` in snip; both exit 1. For 250 letters gdu says `GetFileAttributesEx PATH: The system cannot find the file specified.` Linux is not measured.

## Acceptance criteria

- [ ] A differential case with a root of 300 letters matches gdu on Windows and on Linux.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
