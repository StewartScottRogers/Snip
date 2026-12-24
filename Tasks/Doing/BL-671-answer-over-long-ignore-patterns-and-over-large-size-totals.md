---
id: BL-671
title: Answer over-long ignore patterns and over-large size totals in snip disk as gdu does instead of an unhandled exception
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/DirectoryBrowser.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-671 — Answer over-long ignore patterns and over-large size totals in snip disk as gdu does instead of an unhandled exception

## Goal

`snip disk` answers an ignore pattern longer than a path may be, and sizes whose total does not fit an int64, as gdu 6.0.0 does, instead of ending with an unhandled exception.

## Context

Found while doing BL-657. On Windows `-X FILE` with one line of 100,000 characters ended snip with a `PathTooLongException` from `GoPathTwin.Of`; gdu printed `Error: bufio.Scanner: token too long` (measured on 2026-12-23), as Go's scanner refuses a line over 64 KB. A pattern between Windows's path limit and 64 KB is not measured. `DirectoryBrowser` in the terminal UI adds up sizes with the checked `Enumerable.Sum`, which by reading the code throws for a crafted export of two files of 9e18 bytes; the import itself wraps around since BL-657.

## Acceptance criteria

- [ ] An `-X` file with a line over Go's limit gives gdu's measured error, and a pattern of 40,000 characters gives what gdu gives.
- [ ] A directory whose entries' sizes add up to more than an int64 holds is shown by `DirectoryBrowser` without an exception, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e366762c 4e2b656f 96de3cbe.
