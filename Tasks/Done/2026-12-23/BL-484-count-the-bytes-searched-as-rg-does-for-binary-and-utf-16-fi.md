---
id: BL-484
title: Count the bytes searched as rg does for binary and UTF-16 files
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Documentation/Planning/Decisions/ADR-0340-snip-search-follows-ripgrep-s-buffer-and-position-to-count-the-bytes-searched.md, Documentation/Planning/Decisions/ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-484 — Count the bytes searched as rg does for binary and UTF-16 files

## Goal

The searcher tells how many bytes it searched, so `--stats` and `--json` give rg 16.0.0's number for every file.

## Context

`FileSearcher.CountSearched` in Snip.Ripgrep works it out from the bytes read. rg counts to where its line buffer had been consumed (ReadByLine.run and LineBuffer in ripgrep 16.0.0's crates/searcher), so they differ when a walked file is given up at a NUL byte past the first 64 KiB, with context lines, and in UTF-16 files, where rg counts the decoded bytes. Measured: a 10,866,895-byte file with a NUL at 3,000,000, found by a walk, gives 2947662 (snip 3000000); one with a NUL at 100,000 gives 65508, and 65455 with -A3. Only the reported numbers differ, never the matches.

## Acceptance criteria

- [x] A walked file with a NUL byte past 64 KiB, with and without -A3, and a UTF-16 file give rg 16.0.0's "bytes searched" in unit tests.
- [x] CountingStream is gone from Snip.Ripgrep, or its remaining use is explained there.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- ADR-0340 has the measurements and the design. The number is the position of rg's searcher, so `LineReader` now fills its buffer as rg's does
  and `LineSelection` follows the position. `CountingStream` is deleted.
- `touches` widened: the Matcher library, which now tells whether rg tests lines one by one (`-P`, `\A`, `\z`); the Ripgrep differential
  tests, whose BL-484 case now passes and moved to the ordinary ones; the ADR and its index. No other task in Doing names them.
- Compared 29,624 command lines over 56 files with rg 16.0.0 (Windows). 283 differ only in the number, all with
  `-v --stop-on-nonmatch`. 1,381 differ otherwise, from causes outside this task: BL-755 (items 9 to 11 are new) and BL-817.
- `-z` and pipes: the same number unless a NUL byte or `-v -m` ends the search; then the size of the pipe's reads decides (ADR-0340, BL-755).
- KnownDifferences.txt still has this task's line, because BL-703 holds the file. BL-799 removes it.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1f094ad6 b81cd524 db405df1.
- 2026-12-23: Doing -> Done. snip search counts the bytes searched as rg 16.0.0 does (ADR-0340). Left over: -v --stop-on-nonmatch and -z reads (BL-755), characters past U+FFFF (BL-817).
