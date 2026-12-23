---
id: BL-282
title: Port gdu's --show-annexed-size and --exclusive-size into Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Annex, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Annex, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-282 — Port gdu's --show-annexed-size and --exclusive-size into Snip.Gdu.Scanner

## Goal

snip disk -A counts git-annex'ed files by their key's size and --exclusive-size reports unshared bytes on Linux and macOS, as gdu 6.0.0 does.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's internal/annex reads the size from a git-annex symlink's key; --exclusive-size measures reflinks and APFS clones (pkg/analyze MeasureSharedUsage; Linux and macOS only, ignored on Windows, measured).

## Acceptance criteria

- [ ] snip disk -npA on a fixture with an annexed symlink prints what the pinned gdu prints.
- [ ] snip disk -np --exclusive-size on Linux prints what the pinned gdu prints for a fixture without shared extents.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 77a3ffa6 dec3facc 96de3cbe.
