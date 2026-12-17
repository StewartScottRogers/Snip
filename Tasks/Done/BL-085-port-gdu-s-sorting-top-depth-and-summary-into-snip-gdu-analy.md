---
id: BL-085
title: Port gdu's sorting, top, depth and summary into Snip.Gdu.Analysis
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083]
touches: [Original/Gdu/Snip.Gdu.Analysis.UnitLibrary, Original/Gdu/Snip.Gdu.Analysis.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-085 — Port gdu's sorting, top, depth and summary into Snip.Gdu.Analysis

## Goal

Snip.Gdu.Analysis turns a scanned tree into what gdu 6.0.0's non-interactive mode prints: children largest first or reversed, the top N largest files, the items to a depth, or the total.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate the sorting and the non-interactive report selection in pkg and report/stdout at the tag (--reverse-sort, -t/--top, --depth, -s/--summarize, -a apparent vs disk usage, -A annexed size, hard-link accounting). Reference Snip.Gdu.Scanner's tree model (BL-083). Gdu.md's Listing table has the measured orderings: --top lists files only, absolute paths, largest first; --depth lists the root, then each directory before its children, each level largest first; --top 0 and --depth 0 are ignored. Return a list of entries (item, display path, depth) that Snip.Gdu.Report prints; formatting is not here.

## Acceptance criteria

- [x] Unit tests reproduce the order and selection of Gdu.md's Listing rows for the default listing, --reverse-sort, -t 2, --depth 2 and -s on fixture t.
- [x] Ties keep gdu's order (measure a tie on the pinned binary and pin it in a test).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Analysis.UnitLibrary passes every gate.

## Notes

- Translated gdu 6.0.0's printAnalyzedDir, sortSettings, printTopFiles, printDirWithDepth, TopList and sortFiles, and maruel/natural v1.3.0's Compare (Apache-2.0, recorded in the project CLAUDE.md) into `DiskListingSelector.Select(root, ListingOptions)` returning a `DiskListing` of entries (item, display path, depth). Decisions in ADR-0044.
- Measured on the pinned gdu 6.0.0 (Windows x64) and pinned in tests: size ties list in reverse natural name order (`s10 s2 g f10 f2 d2 d1 F1`, `--reverse-sort` the exact reverse); `-t 3` keeps the first equal files the walk meets (`g f10 f2`); same-named equal files under `-t` list `d2/same` before `d1/same`; several roots tie by base name; `-s` prints the root's base name (`(multiple)` over several roots); `--depth` prints the root by absolute path; a file root prints its total under any mode.
- Choice: the `/` before a listed directory's name stays with Snip.Gdu.Report (BL-086), which reads `DiskListing.IsUnderVirtualTop` for gdu's rule (no `/` before several roots' paths).
- Choice: `-A` (annexed size) is a scan option in gdu (`AnnexedSize` in the analyzer options), and hard-link accounting already lives in the scanner's DiskUsageTotals (BL-083), so neither is here. ListingOptions takes gdu's configured sort-by/sort-order strings for BL-082/BL-088 to fill from the config file.
- Platform: tests use an in-memory file-system seam with '/' paths, no real disk; Measure-CodeQuality.ps1 -Library Snip.Gdu.Analysis.UnitLibrary: 100% line, 100% branch, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b0fe0ba2 924e18d2 f3bf6bb4.
- 2026-12-17: Doing -> Done. Analysis selects and orders gdu's listing, top, depth and summary; ties measured and pinned
