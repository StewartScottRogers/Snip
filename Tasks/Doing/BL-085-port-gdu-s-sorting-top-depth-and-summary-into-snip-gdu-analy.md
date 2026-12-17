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
completed:
---
# BL-085 — Port gdu's sorting, top, depth and summary into Snip.Gdu.Analysis

## Goal

Snip.Gdu.Analysis turns a scanned tree into what gdu 6.0.0's non-interactive mode prints: children largest first or reversed, the top N largest files, the items to a depth, or the total.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate the sorting and the non-interactive report selection in pkg and report/stdout at the tag (--reverse-sort, -t/--top, --depth, -s/--summarize, -a apparent vs disk usage, -A annexed size, hard-link accounting). Reference Snip.Gdu.Scanner's tree model (BL-083). Gdu.md's Listing table has the measured orderings: --top lists files only, absolute paths, largest first; --depth lists the root, then each directory before its children, each level largest first; --top 0 and --depth 0 are ignored. Return a list of entries (item, display path, depth) that Snip.Gdu.Report prints; formatting is not here.

## Acceptance criteria

- [ ] Unit tests reproduce the order and selection of Gdu.md's Listing rows for the default listing, --reverse-sort, -t 2, --depth 2 and -s on fixture t.
- [ ] Ties keep gdu's order (measure a tie on the pinned binary and pin it in a test).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Analysis.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b0fe0ba2 924e18d2 f3bf6bb4.
