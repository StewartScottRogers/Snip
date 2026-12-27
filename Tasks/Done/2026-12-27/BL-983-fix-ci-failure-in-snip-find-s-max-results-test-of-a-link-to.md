---
id: BL-983
title: Fix CI failure in snip find's max-results test of a link to nothing off Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitTests/FdResultLimitTests.cs]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-983 — Fix CI failure in snip find's max-results test of a link to nothing off Windows

## Goal

`Run_MaxResultsReachedAtALinkToNothing_ReportsNothingAfterIt` passes on Linux and macOS as on Windows.

## Context

From BL-931 (083cdf9f). Run on Linux (SDK 10.0.405 container) it fails with `DirectoryNotFoundException` at line 78: `Directory.Delete` does not remove a symbolic link to nothing there; `File.Delete` should. The other 701 tests of `Snip.Fd.UnitTests` passed. Not fixed by BL-981 because BL-932, running then, names the folder in its `touches`.

## Acceptance criteria

- [x] The test passes on Linux, and on CI's Windows, Linux and macOS jobs.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 341dcf8b.
- 2026-12-27: Doing -> Done. The max-results test removes a link to nothing with File.Delete off Windows and passes on all three systems
