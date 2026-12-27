---
id: BL-894
title: Match decomposed accented letters in snip fuzzy as fzf does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary, Original/Fzf/Snip.Fzf.Algorithm.UnitTests, Original/Fzf/Snip.Fzf.Query.UnitLibrary, Original/Fzf/Snip.Fzf.Query.UnitTests, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfDefaultScreenTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-894 — Match decomposed accented letters in snip fuzzy as fzf does

## Goal

A letter with an accent in the query of `snip fuzzy` finds the same letter written as a base letter and a combining mark, as fzf 0.76.0 does.

## Context

Found by BL-714; `--ansi` has no part in it. macOS file names are often written this way. Measured with the pinned fzf 0.76.0 on Windows, in filter mode (`e+U+0301` is two characters, `é` is one):

| Input lines | Query | fzf prints |
|---|---|---|
| `e+U+0301`, `é`, `e` | `é` | `e+U+0301`, `é` (snip prints only `é`) |
| the same | `^é`, `é$`, `'é` | both, too (snip only `é`) |
| `n+U+0303`, `e+U+0301`, `e+U+0300`, `x`, `ñ`, `é` | `ñ` | `n+U+0303`, `ñ` |
| `e+U+0300`, `e+U+0301`, `é` | `è` | `e+U+0300` only |
| `e+U+0301`, `e`, `é` | `!é` | `e` |
| `e+U+0301`, `e`, `é` | `é --literal` | `é` only |
| `e+U+0301`, `e`, `é` | `e+U+0301` | nothing |
| U+1100 U+1161, U+AC00 | U+AC00 | both |

fzf is MIT (ADR-0003). `LatinNormalization` in `Snip.Fzf.Algorithm` folds single characters only.

## Acceptance criteria

- [x] Unit tests pin every row of the table above, measured again on the pinned fzf.
- [x] `FzfDifferentialTests` compares the queries `é`, `^é` and `!é` on input with both spellings.
- [x] `Measure-CodeQuality.ps1` on every changed library passes every gate.

## Notes

- Cause: `FzfUnicodeForms` used .NET's `string.Normalize`, which returns its input under `InvariantGlobalization`, so the port worked in
  the unit tests and not in the built `snip`. `UnicodeNormalization` now does it from Unicode 15.0.0's data, the version in fzf (ADR-0448).
- Measured again, the row for the query `e+U+0301` was wrong: fzf prints `e+U+0301` and `é`. The unit test pins that; the other rows held.
- Found and fixed here: 60 Vietnamese letters with two accents, such as `ế`, were missing from `LatinNormalization`, so `viet` did not find `việt`.
- 738 command lines (term kinds, case, algorithms, schemes, tiebreaks, fields) gave fzf's bytes on Windows; 465 of the first 702 differed before.
- `touches` widened for the differential tests the criteria name, the decision, the notices of the Unicode data and one known difference:
  a mark that starts a line is not shown in the finder.

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: c4cbcbe6 11a02632 2a8c7792.
- 2026-12-25: Doing -> Done. snip fuzzy finds accented letters in both spellings; 738 command lines give fzf's bytes, every gate passes.
