---
id: BL-1015
title: snip search prints wrong lines on macOS beside empty matches (-v with -B, -P with ^ or ^$): 11 unit tests fail
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1015 — snip search prints wrong lines on macOS beside empty matches (-v with -B, -P with ^ or ^$): 11 unit tests fail

## Goal

snip search prints what rg prints on macOS too, beside empty matches.

## Context

Job Build and test (macos-latest): 11 of 916 tests of Snip.Ripgrep.UnitTests fail; Windows and Linux pass. Examples: -v -m2 -B1 \S drops the last line; -P -n --column ^$ prints '3:1:' for '3:'; -P --stats ^$ counts 2 matches for 1. First seen in CI run 52447703107 (commit 3c9e0ae7). The source is the same as in preview.6 (tag v0.1.0-preview.6), so preview.6 has it too: macOS CI jobs of the release commit were cancelled, and the release gate does not run these tests.

## Acceptance criteria

- [x] - [x] The cause of the difference on macOS is found and fixed
- [x] The 11 tests pass in CI on macOS, Linux and Windows

## Notes

- Cause: the tests, not snip. rg never memory-maps on macOS, and snip does the same (`InputSettings.MapsFiles`). The 11 tests pinned
  what rg prints for a mapped file. rg.exe 16.0.0 with `--no-mmap` on Windows prints exactly what macOS CI showed for snip; 28 runs
  (14 command lines, `--mmap` and `--no-mmap`) gave the same output from rg and snip. rg on macOS itself was not run.
- Fix: the 11 command lines moved to `RipgrepMappedFileTests`: mapped answers run on Windows and Linux, unmapped answers on all three
  with `--no-mmap`, and on macOS also with no option and with `--mmap`. No production code changed.
- Empty matches with an empty file, only line feeds, no last line feed or CRLF: rg and snip agreed in 24 runs, and all ended.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 52c72265 7ec046a9.
- 2026-12-29: Doing -> Blocked. Fix pushed as 55544400; criterion 2 waits for a finished macOS CI job on a commit that holds it (runs so far were cancelled by later pushes or are queued). The coordinating session can check it, tick the box and move the task to Done.
- 2026-12-29: Blocked -> Doing. The macOS CI result has arrived. Criteria at claim: 8db3744a 7ec046a9.
- 2026-12-29: Doing -> Done. Build and test passed on Windows, Linux and macOS in CI run 52530760403 (commit 8d15db85).
