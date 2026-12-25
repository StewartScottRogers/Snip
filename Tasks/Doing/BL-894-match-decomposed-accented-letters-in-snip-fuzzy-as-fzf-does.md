---
id: BL-894
title: Match decomposed accented letters in snip fuzzy as fzf does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary, Original/Fzf/Snip.Fzf.Algorithm.UnitTests, Original/Fzf/Snip.Fzf.Query.UnitLibrary, Original/Fzf/Snip.Fzf.Query.UnitTests]
requirement: none
created: 2026-12-24
completed:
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

- [ ] Unit tests pin every row of the table above, measured again on the pinned fzf.
- [ ] `FzfDifferentialTests` compares the queries `é`, `^é` and `!é` on input with both spellings.
- [ ] `Measure-CodeQuality.ps1` on every changed library passes every gate.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: c4cbcbe6 11a02632 2a8c7792.
