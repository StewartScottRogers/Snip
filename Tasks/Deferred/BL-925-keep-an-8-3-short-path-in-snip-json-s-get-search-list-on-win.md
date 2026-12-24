---
id: BL-925
title: Keep an 8.3 short path in snip json's get_search_list on Windows as jq does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.UnitLibrary/JqDiskFiles.cs, Original/Jq/Snip.Jq.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-925 — Keep an 8.3 short path in snip json's get_search_list on Windows as jq does

## Goal

On Windows `get_search_list` of `snip json` gives a `-L` path with its 8.3 short names, as jq 1.8.2 does.

## Context

Measured for BL-888 with `-n -c -L <path> get_search_list`, where `MODULE~1` is the short name of `modules folder`: for `MODULE~1`, `SHORT\MODULE~1` and
`modules folder/../MODULE~1/` jq gives the path that ends in `MODULE~1` (below the working directory's short path when that was given), snip the long
path. Modules are found in both. `JqDiskFiles.ResolvePath` makes the path. .NET gives the long name in `Path.GetFullPath`, `Environment.CurrentDirectory` and `FullName`; `GetFullPathNameW` keeps the short one (ADR-0389, `Snip.Gdu.Scanner`'s `Windows/WindowsFullPath`). Ports never reference each other: the first of BL-921 to BL-914 to need that call moves it to `Shared/`, as a task of its own if other lanes are in the way.

## Acceptance criteria

- [ ] A differential test on Windows compares the three paths above with jq; it ends Inconclusive where the disk makes no short names.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
