---
id: BL-484
title: Count the bytes searched as rg does for binary and UTF-16 files
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-484 — Count the bytes searched as rg does for binary and UTF-16 files

## Goal

The searcher tells how many bytes it searched, so `--stats` and `--json` give rg 16.0.0's number for every file.

## Context

`FileSearcher.CountSearched` in Snip.Ripgrep works it out from the bytes read. rg counts to where its line buffer had been consumed (ReadByLine.run and LineBuffer in ripgrep 16.0.0's crates/searcher), so they differ when a walked file is given up at a NUL byte past the first 64 KiB, with context lines, and in UTF-16 files, where rg counts the decoded bytes. Measured: a 10,866,895-byte file with a NUL at 3,000,000, found by a walk, gives 2947662 (snip 3000000); one with a NUL at 100,000 gives 65508, and 65455 with -A3. Only the reported numbers differ, never the matches.

## Acceptance criteria

- [ ] A walked file with a NUL byte past 64 KiB, with and without -A3, and a UTF-16 file give rg 16.0.0's "bytes searched" in unit tests.
- [ ] CountingStream is gone from Snip.Ripgrep, or its remaining use is explained there.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1f094ad6 b81cd524 db405df1.
