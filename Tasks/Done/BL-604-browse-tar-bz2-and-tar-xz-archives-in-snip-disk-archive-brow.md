---
id: BL-604
title: Browse tar.bz2 and tar.xz archives in snip disk --archive-browsing
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-603]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Archives, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduArchiveBrowsingTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduArchiveDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Viewing/Compressed, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Viewing/Compressed/XzTextTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/Snip.Conformance.Gdu.IntegrationTests.csproj, Documentation/Planning/Decisions, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-604 — Browse tar.bz2 and tar.xz archives in snip disk --archive-browsing

## Goal

snip disk --archive-browsing shows what .tar.bz2, .tbz2, .tar.xz and .txz files hold, as gdu 6.0.0 does.

## Context

BL-279 landed zip, jar, tar and tar.gz (ADR-0215). These four names now raise ArchiveNotYetReadableException, which snip disk answers with exit 2 and the file's name. Read them through the shared decoders in ArchiveBrowser.ReadInto, a block at a time, then remove that exception and its handling. Archives are hostile input: gdu refuses an xz file with too large a dictionary (its xzcheck), so measure and keep that limit, and keep ArchiveLimits.

## Acceptance criteria

- [x] GduArchiveDifferentialTests compares whole, cut and followed .tar.bz2 and .tar.xz files with the pinned gdu, and passes.
- [x] An xz file asking for a dictionary over gdu's limit stays a file and allocates no such dictionary, shown by a test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened: the xz dictionary check was already in the terminal UI's file viewer (BL-540), so it moved to the scanner instead of being written twice; the differential tests compile the scanner tests' `CompressedTars.cs`; the notices name `snip disk`.
- ADR-0343 records the decision and the differences from gdu, all on damaged files. The shared decoders are unchanged.
- Peak memory of an xz file whose many blocks each fill a 64 MiB window is above gdu's: filed as BL-806.
- Under load `GduStoredTuiTests` reached its own 30-second deadline in two runs; the project passes alone in under a second, and the full check passed when run again.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fcc2e60d 18827386 96de3cbe.
- 2026-12-23: Doing -> Done. snip disk --archive-browsing shows what bzip2 and xz tar files hold, with gdu's 64 MiB dictionary limit
