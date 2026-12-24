---
id: BL-485
title: Refuse NUL patterns and over-large regexes, and keep . off invalid UTF-8, as rg does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Search, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Shared/RustRegex/Snip.RustRegex.UnitLibrary, Shared/RustRegex/Snip.RustRegex.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0352-*, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-485 — Refuse NUL patterns and over-large regexes, and keep . off invalid UTF-8, as rg does

## Goal

The matcher closes three differences from rg 16.0.0 found by comparing `snip search` with it, and `--regex-size-limit` works.

## Context

Measured on rg 16.0.0 in BL-066:
- `rg 'a\x00' src` without -a: `rg: pattern contains "\0" but it is impossible to match`, a blank line, `Consider enabling text mode with the --text flag (or -a for short). Otherwise,` and `binary detection is enabled and matching a NUL byte is impossible.`, exit 2. snip searches and exits 1.
- `rg '\w{500}{5}' src`: `rg: compiled regex exceeds size limit of 104857600`, exit 2. snip exits 1. `--regex-size-limit` is refused as not ported.
- `rg -o . f` skips a byte that is not UTF-8 (Latin-1 E9). snip matches it, because .NET decodes it to U+FFFD.

## Acceptance criteria

- [x] The first two command lines give rg 16.0.0's stderr and exit code in unit tests.
- [x] `-o .` on a line with an invalid byte prints only the characters rg prints, in a unit test.
- [x] `--regex-size-limit` is applied, and gone from RipgrepUnportedOptions and from `snip --ai-help`'s refused list.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` was widened, after checking that no task in progress names the paths added: reading a pattern's structure belongs beside the
  translator (`Shared/RustRegex`, which `snip find` uses, so its tests ran too); the searcher decodes the lines; the last of `--binary` and `--text` decides
  whether a NUL is refused (options); and the differential rows marked BL-485 moved.
- ADR-0352 has the design, the measurements and where the estimated size and rg part ways.
- Compared with rg 16.0.0 on 12,500 random command lines (seeded, small patterns, over lines with bytes that are not UTF-8 and files with a NUL). What is left differs for other reasons, now listed in BL-506, BL-755, BL-817, BL-841 and BL-843.
- BL-799 was finished with this task, because both change KnownDifferences.txt.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 18c23fd6 e407b6b2 6ffdf4d1 db405df1.
- 2026-12-24: Doing -> Done. Refusals, size limit and invalid bytes behave as rg 16.0.0; all criteria checked.
