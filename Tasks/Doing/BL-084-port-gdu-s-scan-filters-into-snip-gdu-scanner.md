---
id: BL-084
title: Port gdu's scan filters into Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters]
requirement: none
created: 2026-12-17
completed:
---
# BL-084 — Port gdu's scan filters into Snip.Gdu.Scanner

## Goal

Snip.Gdu.Scanner's filters exclude items as gdu 6.0.0 does for --ignore-dirs, --ignore-dirs-pattern, --ignore-from, --ignore-from-gitignore, --no-hidden, --type, --exclude-type, --min-size, --max-age, --min-age, --since and --until.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate the filter code under pkg/analyze and internal/common at the tag (ignore paths, regular expression patterns, gitignore-style patterns, type and time filters). Put every filter in Snip.Gdu.Scanner.UnitLibrary/Filters, one file each, implementing the filter seam BL-083 defines. Gdu.md's Listing table has the measured answers (-H drops /.h; -T json keeps only .json files and leaves a 512 B entry for a directory without a match; --min-size 500 keeps only /a). Default ignore dirs are /proc,/dev,/sys,/run. Durations: 7d, 2h30m, 1y2mo, 1w; times: RFC3339 or YYYY-MM-DD (whole day). Shared/Ignore may serve the gitignore patterns if it matches gdu; never change Shared/ here (file a task instead).

## Acceptance criteria

- [ ] Each filter option above has a unit test reproducing Gdu.md's measured listing for it on fixture t.
- [ ] Invalid duration and time values give gdu's messages (Gdu.md, Errors table), and --ignore-from with a missing file gives Error: open <file>: <OS text>, pinned per platform where the text differs.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 43fe2e12 9c806a35 b6b5ead5.
