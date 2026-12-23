---
id: BL-279
title: Port gdu's archive browsing (--archive-browsing) into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Archives, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Archives, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-279 — Port gdu's archive browsing (--archive-browsing) into snip disk

## Goal

snip disk --archive-browsing counts zip, jar and tar archives (tar.gz, tar.bz2, tar.xz) as directories, as gdu 6.0.0 does.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's archive browsing is in pkg/analyze (archive readers). System.IO.Compression reads zip, tar and gzip; bzip2 and xz have no BCL reader and must be built by hand in their own library if gdu's output needs them.

## Acceptance criteria

- [ ] snip disk -npa --archive-browsing on a fixture holding a zip and a tar.gz prints what the pinned gdu prints.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2b7d2db4 96de3cbe.
