---
id: BL-670
title: Print snip disk's --depth and --top listings line by line instead of building them in memory
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/TextListingFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour/ColouredTextListingFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListing.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/DiskListingSelectorTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduListingOutputTests.cs, Original/Gdu/Snip.Gdu.UnitTests/RecordingWriter.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-670 — Print snip disk's --depth and --top listings line by line instead of building them in memory

## Goal

`snip disk --depth` and `--top` print their lines as they are made, so memory does not grow with the length of the listing's text.

## Context

Found while doing BL-657 (ADR-0261). `--depth` prints every item's whole path, as gdu does, so a listing can be far larger than its tree: a 160 KB export of 9,997 directories inside each other gives 100 million characters, for which snip used 683 MB (measured on 2026-12-23). Every line's path is held in `ListingEntry.DisplayPath`, then the whole text in one string. Longer names could use up all memory.

## Acceptance criteria

- [x] `snip disk -np -f` with `--depth 99999` of an export of 9,997 directories inside each other stays under 150 MB of memory on the console host, measured and recorded under Notes, with the bytes it printed before.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Touches widened to the tests of the changed code, the Analysis CLAUDE.md and ADR-0363; `ListingEntry.cs` needed no change.
- Entries and lines are made when asked for, and written 16,384 characters at a time up to the end of a line (ADR-0363).
- Measured on Windows with the console host (Release build, not native AOT; best of four alternated runs; highest working set, wall and processor time): `-np --depth 99999 -f` of 9,997 directories inside each other 727 MB, 3.35 s and 2.59 s before; 67 MB, 3.20 s and 2.64 s after, with the same 100,059,973 bytes. With names of ten letters: stopped at 2 GB before, 67 MB after for 549,745,027 bytes. `--depth 99999` of 100,000 real files: 126 MB, 1.26 s and 5.08 s before; 101 MB, 1.20 s and 5.23 s after. `--top 1000` of them did not change.
- The same export through the MCP server, which stops at its limit: 729 MB before, 67 MB after.
- `--top` with a large number is slow, before as after: BL-849.
- Before and after gave the same bytes, standard error and exit code: 638 runs each on Windows and on Linux (listings, `--db`, `--archive-browsing`, exports, broken input, hard links, a closed directory, names with control characters and bytes that are not UTF-8), but for the time in 6 exports, which are the same without it; and 40 at a terminal on Linux, in colour and not. `| head -1` ends with 0 and nothing on standard error, as before.
- Differential tests against gdu 6.0.0: Windows 231 passed, 0 failed, 43 skipped; Linux 227 passed, 5 failed (the known `--archive-browsing` exports, BL-166), 42 skipped.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 9ff8af65 96de3cbe.
- 2026-12-24: Doing -> Done. snip disk writes a listing while it makes it: 67 MB instead of 727 MB for the deepest export it reads
