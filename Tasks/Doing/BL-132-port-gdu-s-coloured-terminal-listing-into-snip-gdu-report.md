---
id: BL-132
title: Port gdu's coloured terminal listing into Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-086]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/Colour]
requirement: none
created: 2026-12-17
completed:
---
# BL-132 — Port gdu's coloured terminal listing into Snip.Gdu.Report

## Goal

Snip.Gdu.Report prints gdu 6.0.0's coloured listing when gdu would (stdout a terminal, no -c): the wider columns and colour escapes of print.go.

## Context

gdu's print.go (internal/stdout at v6.0.0, MIT) uses `%s %23s %s`, `%s %23s %25s %s` and `%20s %s` when UseColors is on, with fatih/color escapes (orange size, red count, blue directory, cyan symlink). BL-086 ported only the no-colour form (ADR-0058): TextListingFormatter and TextListingOptions in Snip.Gdu.Report.UnitLibrary/Text. Measure the binary on a terminal (or with forced colour) before pinning bytes; widen touches to TextListingFormatter.cs and TextListingOptions.cs when the colour form needs a flag there.

## Acceptance criteria

- [ ] A unit test pins the coloured bytes of each of the listing kinds (children, -C, top files, depth, total) as measured from gdu 6.0.0.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 5e11de22 45a3a303.
