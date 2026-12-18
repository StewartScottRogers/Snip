---
id: BL-131
title: Mark gdu's empty directories with the e flag in Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-129]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskItemFlag.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskUsageTotalsTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-131 — Mark gdu's empty directories with the e flag in Snip.Gdu.Scanner

## Goal

snip disk -C and the listing print gdu 6.0.0's flag e before an empty directory, as gdu does.

## Context

gdu is MIT (Gdu.md); its flag for an empty directory is 'e' (pkg/analyze/dir.go at v6.0.0). Measured with gdu 6.0.0 during BL-086: a fixture w holding an empty directory e and a directory many of 1250 empty files prints `e     512 B /e` and `        0 B /many` under -npa w, and `e     512 B           0 /e` under -npaC w. DiskItemFlag has no Empty constant and the scanner never sets it. Find where gdu sets the flag (and what flag wins over it) and port it; depends on BL-129, which changes DiskUsageTotals.

## Acceptance criteria

- [ ] A unit test scans an empty directory and gets the flag e; Snip.Gdu.Report's TextListingFormatter prints `e     512 B /e` for it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 1301d966 45a3a303.
