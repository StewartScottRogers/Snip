---
id: BL-811
title: Name a missing file with snip data -I as mlr does on Linux and macOS when it looks like a URL
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerInPlaceRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerInPlaceRunTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-811 — Name a missing file with snip data -I as mlr does on Linux and macOS when it looks like a URL

## Goal

`snip data -I` on Linux and macOS gives mlr 6.24.0's message for a missing file whose name starts with `http://`, `https://` or `file://`.

## Context

Found by BL-704, which ran BL-703's `MillerInPlaceDifferentialTests` on Linux for the first time: two cases of `Run_InPlaceThatFails_MatchesMlr` fail there, only in standard error. Exit code 1 and what the files hold are the same, so no data is at risk.

- `-I --csv put '$a=9' x.csv file://y.csv y.csv`: mlr `mlr: stat file://y.csv: no such file or directory`, snip `mlr: http://, https://, and file:// URLs are not updateable in place`.
- The same with `http://127.0.0.1/z.csv`.

mlr asks whether the file exists before it looks at the name (`processFileInPlace` in `pkg/entrypoint/entrypoint.go`). On Windows such a name is invalid rather than missing, so there mlr gives the URL message, as snip does. On Linux it gives that message too when the file exists (`file:/q` for `file://q`, measured).

## Acceptance criteria

- [ ] `MillerInPlaceDifferentialTests` passes on Windows and on Linux with the pinned mlr.
- [ ] Unit tests pin the message for a missing and for an existing file of such a name, each on the platforms it holds for.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 17e3426f c1ef3f87 45a3a303.
