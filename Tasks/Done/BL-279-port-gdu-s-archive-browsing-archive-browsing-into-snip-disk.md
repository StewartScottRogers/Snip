---
id: BL-279
title: Port gdu's archive browsing (--archive-browsing) into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Archives, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskDirectory.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanOptions.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Archives, Original/Gdu/Snip.Gdu.Scanner.UnitTests/InMemoryScanFileSystem.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskItemOrder.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/DiskItemOrderTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitTests, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduArchiveDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0215-snip-disk-browses-archives-with-its-own-zip-and-tar-readers-and-bounds-what-they-read.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-279 — Port gdu's archive browsing (--archive-browsing) into snip disk

## Goal

snip disk --archive-browsing counts zip, jar and tar archives (tar.gz, tar.bz2, tar.xz) as directories, as gdu 6.0.0 does.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's archive browsing is in pkg/analyze (archive readers). System.IO.Compression reads zip, tar and gzip; bzip2 and xz have no BCL reader and must be built by hand in their own library if gdu's output needs them.

## Acceptance criteria

- [x] snip disk -npa --archive-browsing on a fixture holding a zip and a tar.gz prints what the pinned gdu prints.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` was widened because browsing happens inside the scan: the scanner puts the archives in its tree, `GduDiskRun` decides when gdu opens them, and `DiskItemOrder` sorts names whose path has a `/` on Windows. No other task in `Doing` names these files; `IScanFileSystem.cs` is BL-344's, so archives are opened through `ScanOptions.OpenArchive` instead.
- Zip, jar, tar and tar.gz are done (ADR-0215). Tar files compressed with bzip2 or xz answer exit 2 with the file's name, and the terminal UI answers that the option is not yet ported: BL-279 filed BL-599 (shared decoders), BL-600 (those tar files) and BL-601 (the terminal UI).
- `-npa` alone opens no archive, in gdu as in snip; the scans that do (`--sequential`, `--depth`, `--top`, `--db`) are compared too, in `GduArchiveDifferentialTests`.
- Found and filed as BL-602: `-t` over twelve orders tied files unlike gdu, with or without archives.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2b7d2db4 96de3cbe.
- 2026-12-22: Doing -> Done. snip disk --archive-browsing shows what zip, jar, tar and tar.gz archives hold, as gdu 6.0.0 does; bzip2 and xz tar files and the terminal UI are BL-600 and BL-601.
