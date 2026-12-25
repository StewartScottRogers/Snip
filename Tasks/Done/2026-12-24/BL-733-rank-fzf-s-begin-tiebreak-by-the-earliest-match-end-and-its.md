---
id: BL-733
title: Rank fzf's begin tiebreak by the earliest match end and its pathname tiebreak by rune in Snip.Fzf.Filter
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfRanking.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfRankingTests.cs, Documentation/Product/Upstreams/Fzf.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-733 — Rank fzf's begin tiebreak by the earliest match end and its pathname tiebreak by rune in Snip.Fzf.Filter

## Goal

`snip fuzzy` orders lines whose scores tie as fzf 0.76.0 does under `--tiebreak=begin`, and under `--tiebreak=pathname`
and `--scheme=path` when a path holds characters outside ASCII, in the headless filter and in the finder.

## Context

Found by BL-461 with generated paths and queries run through the pinned fzf 0.76.0 on Windows. fzf (MIT) computes both in
`buildResultFromBounds` in `src/result.go`; `FzfRanking` differs in two places:

- `begin`: fzf takes the earliest match end (`minEnd - whitePrefixLen`); `FzfRanking.CriterionPoint` takes the earliest
  match begin. Measured: `fzf --tiebreak=begin --filter="'aaa 'b"` on `aaa b`, `b aaa` prints `b aaa` first.
- `pathname`: fzf finds the last `/` or `\` as a rune index; `FzfRanking.Pathname` counts UTF-8 bytes, and its comment
  says fzf does. Measured: `fzf --tiebreak=pathname --filter="'ab"` on `éé/ab`, `zz/ab` keeps the input order.

With both corrected in a trial build, 5,952 generated cases (every list of up to three tiebreaks, all schemes, `--tac`,
`--no-sort`, both algorithms, `--exact`, `--nth`, both separators, ASCII and not) had no difference on Windows.

## Acceptance criteria

- [x] `FzfRankingTests` pins both measured orders above, with the command and the date in a comment.
- [x] The fast tests of every `Snip.Fzf.*` project are green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.
- [x] The row for this task is gone from the known gaps in `Documentation/Product/Upstreams/Fzf.md`.

## Notes

- 2026-12-24: 1,200 generated cases against the pinned fzf 0.76.0 on Windows, with characters outside the BMP and combining
  marks throughout: 800 with valid UTF-8 and 200 with single invalid bytes had no difference. Of 200 with sequences cut short,
  3 differed in order, runs of U+FFFD counted as one: fzf reads one U+FFFD for each byte, .NET one for each sequence. That is
  noted in `KnownDifferences.txt` (added to `touches`; a shared list file), not a task. An accented query letter was left out: BL-894.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 4f346337 35a16236 55d1e1a8.
- 2026-12-24: Doing -> Done. snip fuzzy orders tied lines under --tiebreak=begin and pathname as fzf 0.76.0 does, characters outside ASCII included.
