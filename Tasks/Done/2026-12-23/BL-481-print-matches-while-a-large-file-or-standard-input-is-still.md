---
id: BL-481
title: Print matches while a large file or standard input is still being searched in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md, Documentation/Planning/Decisions/ADR-0192-snip-ends-a-command-when-the-reader-of-its-output-has-gone.md, Documentation/Planning/Decisions/ADR-0317-snip-search-prints-each-match-as-it-is-found-on-one-thread-and-holds-output-back-as-ripgrep-does.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-481 — Print matches while a large file or standard input is still being searched in snip search

## Goal

`snip search` prints matches of a single file or of standard input as it finds them, and does not hold them all in memory.

## Context

ADR-0176: every file's output is built whole and written when its search ends. rg with one thread writes as it goes, so `tail -f log | rg x` shows matches at once, while snip shows nothing until the input ends. `--line-buffered` is accepted and changes nothing.

## Acceptance criteria

- [x] A test whose standard input has given a matching line but has not ended sees that line on standard output.
- [x] A walk with one thread, and one file, print the same bytes as before in every existing test.
- [x] ADR-0176's consequence and `snip --ai-help` say what now happens, `--line-buffered` included.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- The design and what was measured on rg 16.0.0 are in ADR-0317. Snip prints a match on standard input before it waits for more; rg does
  that only with `--line-buffered` or on a terminal.
- `touches` was widened. The printer had to take a file line by line, and the searcher to hand on a line that ends in the first three
  bytes. The ripgrep Integration tests gained cases for pipes and for a file found binary after a match, and ADR-0176 and ADR-0192 said
  what is no longer true. `KnownDifferences.txt` loses two lines that a merge had brought back; that was asked for with this task.
- Existing expectations changed: `Run_ReaderOfThePipeGoes_ExitsAsRgDoes` said that small output on one thread exits 1. rg exits 0,
  measured with a reader that had gone before rg started.
- Compared with rg 16.0.0 on Windows, on small made-up files: 2,997 command lines (stdout, stderr and exit code; times left out). 74
  differ: 67 only in `binary_offset` of `--json` (BL-483), and 7 only in the order in which several threads finish files. Files locked by
  another process and read with `--mmap` were left out: rg's memory map ignores such a lock and snip does not, as before.
- Speed on a 172,888,896-byte file through a pipe, before and after, runs alternating on a busy computer, best of 6: 463 bytes of matches
  2,766 and 3,042 ms (processor time 1,938 and 2,031 ms); 10 MB of matches 4,304 and 4,207 ms (2,594 and 2,438 ms). Best of 3 with every
  line matching: 6,460 and 2,988 ms, with a peak of about 1,234 and 57 MiB.
- 100 MB of matching lines on standard input: a peak of 55 MiB, with `-c` too, and 63 MiB with `--json`.
- `--stats` counts other bytes than rg for a file found binary with context lines, as before (BL-484).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 77847550 12a159c6 2676c055 db405df1.
- 2026-12-23: Doing -> Done. Delivered: matches are printed while the search goes on; gates, fast and differential tests pass.
