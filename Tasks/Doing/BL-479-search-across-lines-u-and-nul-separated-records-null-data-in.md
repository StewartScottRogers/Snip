---
id: BL-479
title: Search across lines (-U) and NUL-separated records (--null-data) in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-479 — Search across lines (-U) and NUL-separated records (--null-data) in snip search

## Goal

`-U`/`--multiline`, `--multiline-dotall` and `--null-data` behave as in rg 16.0.0.

## Context

BL-066 refuses both options with exit 2, because the matcher, searcher and printer work on one line ended by LF at a time. rg reads a whole file into memory for -U only when the pattern can match a line feed. Split this task if the two options do not fit one run.

## Acceptance criteria

- [ ] A pattern that matches across lines gives rg 16.0.0's output in standard, -c, --count-matches, -o, -r, --vimgrep and --json modes, in unit tests.
- [ ] `--null-data` splits and prints records as rg 16.0.0 does, in unit tests.
- [ ] Both are gone from RipgrepUnportedOptions and from `snip --ai-help`'s refused list.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0593edd5 6ec477ee 4e5f45a5 db405df1.
