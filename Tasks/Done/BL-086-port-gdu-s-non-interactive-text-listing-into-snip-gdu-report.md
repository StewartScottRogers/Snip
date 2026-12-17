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
completed: 2026-12-17
---
# BL-086 — Port gdu's non-interactive text listing into Snip.Gdu.Report

## Goal

Snip.Gdu.Report prints gdu 6.0.0's non-interactive text listing byte for byte: size column, units, item counts and names.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate report/stdout (or cmd/gdu/app's stdout UI) at the tag. Put the code in Snip.Gdu.Report.UnitLibrary/Text and tests in Snip.Gdu.Report.UnitTests/Text; add the project references to Snip.Gdu.Scanner and Snip.Gdu.Analysis. Gdu.md's Listing table and Units paragraph have the measured bytes: right-aligned size column, directories prefixed /, binary prefixes with one decimal and plain bytes below 1024, --si decimal prefixes (1023 B is 1.0 kB), -k KiB/kB, --no-prefix raw numbers with a wider column, -C an item count column, -s the total with the path as given. Output to a pipe has no colour; -c, -u, -M, -B changed nothing measured: measure again and pin.

## Acceptance criteria

- [x] Each row of Gdu.md's Listing table and the Units paragraph is a unit test that compares the exact bytes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Report.UnitLibrary passes every gate.

## Notes

- Translated internal/stdout/print.go (printItem, printItemPath, printTotalItem, formatSize) and internal/common/ui.go (SplitSize, SplitCount, FormatBlockSize) at v6.0.0 into Snip.Gdu.Report.UnitLibrary/Text: TextListingFormatter, DiskSizeText, ItemCountText, GoOneDecimalText, TextListingOptions, FixedSizeUnit. Decisions in ADR-0056.
- Measured with the pinned gdu 6.0.0 on Windows: every Listing row and the Units paragraph as in Gdu.md; Go's %.1f breaks a tie to even (1280 B is 1.2 KiB, 1250 B is 1.2 kB, 1250 items is 1.2k), which .NET's F1 does not, so GoOneDecimalText rounds ties itself; BLOCK_SIZE=kB gives `        6kB /a`; an empty directory gets flag `e` (the scanner does not set it yet: BL-131).
- Tests drive the real scanner and DiskListingSelector over an in-memory '/'-separated tree (Text/InMemoryScanTree.cs), so absolute paths are /work/... on every platform. Filter rows (-H, -i, -T, -E, --min-size) are pinned on trees holding what the filter leaves; the filters are the scanner's (BL-084, BL-129).
- Only the no-colour form (what gdu prints to a pipe) is ported. Follow-ups filed: BL-131 (flag e), BL-132 (coloured terminal form), BL-133 (BLOCK_SIZE parsing), BL-134 (--show-symlink-target).
- Measure-CodeQuality: Snip.Gdu.Report.UnitLibrary 100% line, 100% branch, worst CRAP 8. Fast tests green on Windows; nothing in the change depends on the platform, which covers Linux and macOS CI.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 212fef40 f1dc1670.
- 2026-12-17: Doing -> Done. Snip.Gdu.Report prints gdu 6.0.0's non-interactive text listing byte for byte
