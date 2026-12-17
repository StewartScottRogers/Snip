---
id: BL-086
title: Port gdu's non-interactive text listing into Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083, BL-085]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text, Original/Gdu/Snip.Gdu.Report.UnitTests/Text, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Snip.Gdu.Report.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.Report.UnitTests/Snip.Gdu.Report.UnitTests.csproj]
requirement: none
created: 2026-12-17
completed:
---
# BL-086 — Port gdu's non-interactive text listing into Snip.Gdu.Report

## Goal

Snip.Gdu.Report prints gdu 6.0.0's non-interactive text listing byte for byte: size column, units, item counts and names.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate report/stdout (or cmd/gdu/app's stdout UI) at the tag. Put the code in Snip.Gdu.Report.UnitLibrary/Text and tests in Snip.Gdu.Report.UnitTests/Text; add the project references to Snip.Gdu.Scanner and Snip.Gdu.Analysis. Gdu.md's Listing table and Units paragraph have the measured bytes: right-aligned size column, directories prefixed /, binary prefixes with one decimal and plain bytes below 1024, --si decimal prefixes (1023 B is 1.0 kB), -k KiB/kB, --no-prefix raw numbers with a wider column, -C an item count column, -s the total with the path as given. Output to a pipe has no colour; -c, -u, -M, -B changed nothing measured: measure again and pin.

## Acceptance criteria

- [ ] Each row of Gdu.md's Listing table and the Units paragraph is a unit test that compares the exact bytes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Report.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 212fef40 f1dc1670.
