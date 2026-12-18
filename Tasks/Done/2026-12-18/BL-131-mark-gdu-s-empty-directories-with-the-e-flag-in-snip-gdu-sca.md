---
id: BL-131
title: Mark gdu's empty directories with the e flag in Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-129]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskItemFlag.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskUsageTotalsTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/TextListingFormatterTests.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/InMemoryScanTree.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDifferentialTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-131 — Mark gdu's empty directories with the e flag in Snip.Gdu.Scanner

## Goal

snip disk -C and the listing print gdu 6.0.0's flag e before an empty directory, as gdu does.

## Context

gdu is MIT (Gdu.md); its flag for an empty directory is 'e' (pkg/analyze/dir.go at v6.0.0). Measured with gdu 6.0.0 during BL-086: a fixture w holding an empty directory e and a directory many of 1250 empty files prints `e     512 B /e` and `        0 B /many` under -npa w, and `e     512 B           0 /e` under -npaC w. DiskItemFlag has no Empty constant and the scanner never sets it. Find where gdu sets the flag (and what flag wins over it) and port it; depends on BL-129, which changes DiskUsageTotals.

## Acceptance criteria

- [x] A unit test scans an empty directory and gets the flag e; Snip.Gdu.Report's TextListingFormatter prints `e     512 B /e` for it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Measured gdu 6.0.0 (Windows) on w = {e/ (empty), f/inner/ (empty), g/x/, g/y/, h/a.txt, many/z1..z3 (empty files)}: only a directory whose listing has no entries at all gets `e` (e, f/inner, g/x, g/y, and the root w/e under `-np w/e w/f`). A directory emptied by a filter does not: many under `-T json` and h under `-E txt` print 512 B with no flag; f (holding only an empty directory) never gets it. An imported analysis (`-f`) never shows `e`, and the JSON export carries no flag for it. `!` (unreadable) wins, since the flag comes from the directory read.
- So the flag is set where the directory is read (DirectoryScan.ReadEntriesAsync), not in DiskUsageTotals, which cannot tell a truly empty directory from a filtered one. Touches widened to DirectoryScan.cs, DirectoryScannerTests.cs, the Report tests (InMemoryScanTree gained a filter overload so the -T json / -E txt rows are built with the real FileTypeFilter, not hand-emptied directories that now rightly show `e`) and GduDifferentialTests.cs (fixture w, rows `-npa w`, `-npaC w`, `-npa -E txt w`); no Doing task touched them. DiskUsageTotals.cs needed no change.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 1301d966 45a3a303.
- 2026-12-18: Doing -> Done. snip disk flags a directory read with no entries 'e' as gdu 6.0.0 does (-npa w prints 'e     512 B /e'); differential rows added
