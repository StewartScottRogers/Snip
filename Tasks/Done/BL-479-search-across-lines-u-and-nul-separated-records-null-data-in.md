---
id: BL-479
title: Search across lines (-U) and NUL-separated records (--null-data) in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Flags/RipgrepInputAndSearchFlags.cs, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags/RipgrepFlagParsingTests.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-479 — Search across lines (-U) and NUL-separated records (--null-data) in snip search

## Goal

`-U`/`--multiline`, `--multiline-dotall` and `--null-data` behave as in rg 16.0.0.

## Context

BL-066 refuses both options with exit 2, because the matcher, searcher and printer work on one line ended by LF at a time. rg reads a whole file into memory for -U only when the pattern can match a line feed. Split this task if the two options do not fit one run.

## Acceptance criteria

- [x] A pattern that matches across lines gives rg 16.0.0's output in standard, -c, --count-matches, -o, -r, --vimgrep and --json modes, in unit tests.
- [x] `--null-data` splits and prints records as rg 16.0.0 does, in unit tests.
- [x] Both are gone from RipgrepUnportedOptions and from `snip --ai-help`'s refused list.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` was widened, with no other task in Doing naming these files: `--crlf` and `--null-data`, and `-U` and `--stop-on-nonmatch`,
  each undo the other in rg, which the flag table decides; the differential cases, KnownDifferences.txt and ADR-0301 go with the port.
- About 5,800 command lines were compared with rg 16.0.0. What still differs is listed in BL-750, or belongs to BL-483, BL-484 or BL-485.
- .NET's engine that does not backtrack passes over some matches, so it only tells whether a line matches (ADR-0301).
- The empty match at the end of an unterminated last line (BL-491) went with the shared match finder, and that task is closed with this one.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0593edd5 6ec477ee 4e5f45a5 db405df1.
- 2026-12-23: Doing -> Done. Both options match rg 16.0.0 in unit and differential tests; five libraries at 100% coverage with no failing member. Small residuals are BL-750.
