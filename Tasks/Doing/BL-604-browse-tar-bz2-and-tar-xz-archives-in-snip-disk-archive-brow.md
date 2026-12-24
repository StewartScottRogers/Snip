---
id: BL-604
title: Browse tar.bz2 and tar.xz archives in snip disk --archive-browsing
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-603]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Archives, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduArchiveBrowsingTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduArchiveDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-604 — Browse tar.bz2 and tar.xz archives in snip disk --archive-browsing

## Goal

snip disk --archive-browsing shows what .tar.bz2, .tbz2, .tar.xz and .txz files hold, as gdu 6.0.0 does.

## Context

BL-279 landed zip, jar, tar and tar.gz (ADR-0215). These four names now raise ArchiveNotYetReadableException, which snip disk answers with exit 2 and the file's name. Read them through the shared decoders in ArchiveBrowser.ReadInto, a block at a time, then remove that exception and its handling. Archives are hostile input: gdu refuses an xz file with too large a dictionary (its xzcheck), so measure and keep that limit, and keep ArchiveLimits.

## Acceptance criteria

- [ ] GduArchiveDifferentialTests compares whole, cut and followed .tar.bz2 and .tar.xz files with the pinned gdu, and passes.
- [ ] An xz file asking for a dictionary over gdu's limit stays a file and allocates no such dictionary, shown by a test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fcc2e60d 18827386 96de3cbe.
