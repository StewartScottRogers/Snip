---
id: BL-481
title: Print matches while a large file or standard input is still being searched in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-481 — Print matches while a large file or standard input is still being searched in snip search

## Goal

`snip search` prints matches of a single file or of standard input as it finds them, and does not hold them all in memory.

## Context

ADR-0176: every file's output is built whole and written when its search ends. rg with one thread writes as it goes, so `tail -f log | rg x` shows matches at once, while snip shows nothing until the input ends. `--line-buffered` is accepted and changes nothing.

## Acceptance criteria

- [ ] A test whose standard input has given a matching line but has not ended sees that line on standard output.
- [ ] A walk with one thread, and one file, print the same bytes as before in every existing test.
- [ ] ADR-0176's consequence and `snip --ai-help` say what now happens, `--line-buffered` included.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 77847550 12a159c6 2676c055 db405df1.
