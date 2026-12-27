---
id: BL-906
title: Read a size past 64 bits in snip disk -f as gdu does on arm64
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json, Original/Gdu/Snip.Gdu.Report.UnitTests/Json]
requirement: none
created: 2026-12-24
completed:
---
# BL-906 — Read a size past 64 bits in snip disk -f as gdu does on arm64

## Goal

`snip disk -f` reads a size past 64 bits as gdu 6.0.0 does on the same kind of processor.

## Context

First gdu comparison on a Mac (BL-869): Integration run 51605342217 at c11390b7, job 159531579717, macOS arm64. `Import_CraftedExport_MatchesGdu` with `"dsize":1e19` and `-s --no-prefix` fails there and passes on Windows and Linux x64. gdu prints a total of -9223372036854775806 and snip -9223372036854775805. The likely cause, not confirmed: Go leaves the conversion of such a float to the processor, where x64 gives the lowest 64-bit integer and arm64 the highest, and snip always does as x64 (`GoJsonNumber`). BL-815 is the like for jq.

## Acceptance criteria

- [ ] The row passes on macOS arm64 or its difference is in `KnownDifferences.txt` with the reason, and it still passes on x64.
- [ ] NaN, infinity where it can be read, negative values and other options that convert a float are looked at too.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low: only a size past 64 bits in a hand-made export, on arm64
- 2026-12-26: Deferred -> Backlog. Raised to Normal: its row fails in the macOS Integration job (run 52030907530), so the published results show a failure.
- 2026-12-26: Backlog -> Doing. Criteria at claim: e6c45848 77ec7c04 8374a2f7.
