---
id: BL-166
title: Export gdu's shsize and directory dev attributes from Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-087]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskDirectory.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskFile.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskDirectoryTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisWriter.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisReader.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/ImportedFiles.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisWriterTests.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisReaderTests.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/InMemoryScanTree.cs, Documentation/Planning/Decisions/ADR-0072-gdu-json-export-and-import-use-a-hand-built-go-compatible-json-reader.md, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-166 — Export gdu's shsize and directory dev attributes from Snip.Gdu.Report

## Goal

`JsonAnalysisWriter` writes gdu 6.0.0's `shsize` on a file and `dev` on a directory whose device differs from its parent's, as `pkg/analyze/encode.go` at v6.0.0 does.

## Context

BL-087 ported the export and import (ADR-0072) but left out `shsize` (the scanner keeps no shared usage) and a directory's `dev` (`DiskDirectory` keeps no device). Both are 0 on Windows, so only Linux and macOS show them. encode.go writes `,"dev":N` after `mtime` on a non-top directory whose device differs from its parent's, and `,"shsize":N` after `dsize` on a file whose shared usage is above zero. gdu is MIT (Documentation/Product/Upstreams/Gdu.md). Import already reads `dev` for hard-link counting (`ImportedFiles`).

## Acceptance criteria

- [x] A tree whose subdirectory lies on another device exports `"dev":<n>` on that directory only, pinned by a unit test in Snip.Gdu.Report.UnitTests/Json.
- [x] A file with shared usage exports `"shsize":<n>` after `dsize`, and `--output-attrs` without `shsize` or `dev` leaves them out, pinned by unit tests.
- [x] `GduExportDifferentialTests` passes on Linux with the pinned gdu, its `--archive-browsing` rows included.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary,Snip.Gdu.Report.UnitLibrary passes every gate.

## Notes

- 2026-12-23 (BL-731), measured on Linux: gdu writes `"dev":0` on an archive read as a directory (`--archive-browsing`) and snip does not. Five rows of `Export_WholeOrCut_MatchesGdu` fail there for that reason alone, before and after BL-731.
- 2026-12-23 (BL-598), measured on Linux: gdu also writes `"dev":0` on a directory it cannot `lstat` (one inside a directory that may be listed but not searched).
- 2026-12-24: `shsize` was already written since BL-282, and BL-677 compared it with gdu on XFS and btrfs; this task adds its focused unit tests and keeps it on import. New here is `dev`.
- Touches widened: the importer keeps both attributes as gdu's does, and ADR-0072 and Gdu.md said they were not written.
- Memory: one 8-byte device for each directory, none more for a file. ADR-0072 holds the decision; no new ADR.
- Measured on Linux with the pinned gdu in a container: `GduExportDifferentialTests` 45 of 45, and 30 command lines on a tree with two tmpfs mounts, hard links and a tar, as root and as a user who cannot search one directory: no difference.

## Log

- 2026-12-17: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Raised to Normal: five rows of Export_WholeOrCut_MatchesGdu fail on Linux for want of it, and a failed Integration test holds back every merge to master.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f7cd6830 a6137751 e20cdb37 d6fccfa2.
- 2026-12-24: Doing -> Done. snip disk -o writes dev where a directory's device changes, as gdu does, and an import keeps dev and shsize; the archive-browsing exports match gdu on Linux.
