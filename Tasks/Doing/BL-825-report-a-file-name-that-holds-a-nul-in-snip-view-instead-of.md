---
id: BL-825
title: Report a file name that holds a NUL in snip view instead of crashing
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/DiskBatFiles.cs, Original/Bat/Snip.Bat.UnitTests/DiskBatFilesTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-825 — Report a file name that holds a NUL in snip view instead of crashing

## Goal

snip view reports a file name that holds a NUL character as bat 0.27.0 does, and goes on with the next file.

## Context

Found by BL-647. A config file with a line that holds only a NUL gives a file of that name; an MCP or API call can give one too. Measured on 2026-12-23 (Linux x64): bat prints the other files, then `[bat error]: '<NUL>': file name contained an unexpected NUL byte`, exit 1. snip view ends with an unhandled ArgumentException from File.ReadAllBytes in `DiskBatFiles.Read` (exit 134).

## Acceptance criteria

- [ ] A unit test pins the message, the exit code 1 and that the other files are printed.
- [ ] Every other place snip view opens a FILE argument's path (size, Git changes) is checked with such a name.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5c90aec2 d79881d9 8374a2f7.
