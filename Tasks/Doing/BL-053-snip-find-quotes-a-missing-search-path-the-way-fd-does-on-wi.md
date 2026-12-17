---
id: BL-053
title: snip find quotes a missing search path the way fd does on Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchRootsTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-053 — snip find quotes a missing search path the way fd does on Windows

## Goal

snip find prints fd 10.5.2's exact text for a search path that is not a directory on Windows.

## Context

Measured in BL-051 with the pinned fd on Windows: `fd -- x C:\missing` prints `[fd error]: Search path "C:\\missing" is not a directory.` with every backslash doubled (Rust's Debug quoting), while snip prints the path with single backslashes. Check how fd quotes the path on Linux and macOS (Debug quoting escapes quotes and control characters too) and match it; FdSearchRoots.cs writes the message.

## Acceptance criteria

- [ ] On Windows the message doubles each backslash as fd 10.5.2 does, checked against the pinned binary, with a unit test in Snip.Fd.UnitTests.
- [ ] Platform-neutral tests: a path with a quote or backslash is pinned per platform where fd's answer differs.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: fbc1945b 55efc8dd 245868ff.
