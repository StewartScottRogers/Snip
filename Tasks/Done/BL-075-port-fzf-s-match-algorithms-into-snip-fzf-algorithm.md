---
id: BL-075
title: Port fzf's match algorithms into Snip.Fzf.Algorithm
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary, Original/Fzf/Snip.Fzf.Algorithm.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-075 — Port fzf's match algorithms into Snip.Fzf.Algorithm

## Goal

Snip.Fzf.Algorithm scores a candidate against a pattern exactly as fzf 0.76.0 does: fuzzy v1 and v2, exact, prefix, suffix and equal matches, with fzf's bonuses, gap penalties and match positions.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate src/algo/algo.go (and src/algo/normalize.go for latin normalisation, off with --literal). The scoring schemes default, path and history change the bonuses. Case sensitivity and normalisation are inputs, not decided here. Query (BL-077) and Filter (BL-078) build on this API, so keep it a small public surface: a match function returning score and positions or no match.

## Acceptance criteria

- [x] Snip.Fzf.Algorithm.UnitLibrary exposes fuzzy (v2, falling back to v1 as fzf does), exact, prefix, suffix and equal match functions returning fzf's score and positions, or no match.
- [x] The bonuses and penalties of the default, path and history schemes match fzf 0.76.0's constants; unit tests pin scores for inputs from the measurements in Fzf.md (for example query rs against src/main.rs and src/sub/lib.rs under --scheme=path ranks src/sub/lib.rs first).
- [x] Case-insensitive and latin-normalised matching are covered, normalisation switchable off.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Algorithm.UnitLibrary passes every gate.

## Notes

- Translated fzf v0.76.0 src/algo/algo.go and normalize.go into MatchAlgorithms (FuzzyMatchV2/V1, ExactMatch, ExactMatchBoundary, PrefixMatch, SuffixMatch, EqualMatch), ScoringScheme (FromName default|path|history, fzf's constants and bonus matrix), MatchSettings, MatchResult and LatinNormalization. Decisions (no prefilter or 1/2-char special cases, slab fallback, range positions for contiguous matches, Start without positions) in ADR-0040.
- Measured with the pinned fzf 0.76.0 (`-f <q> --tiebreak=index`, score order only): `fb` over 15 lines in all three schemes, `ba` with --algo=v1 and -e, `cafe` with and without --literal; every ranking matched the translation, and the unit tests pin those scores. `rs` under --scheme=path scores src/main.rs and src/sub/lib.rs alike (56); fzf ranks lib.rs first by the path scheme's pathname tiebreak, which is Filter's (BL-078) work.
- Measure-CodeQuality.ps1 -Library Snip.Fzf.Algorithm.UnitLibrary: 0 failing members. CI on Linux and macOS: the tests use no file system or OS text and pin the path separator, so they are platform-neutral; fast tests green here.
- --ai-help unchanged: no subcommand or option changes in this task.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 10099c26 acdae0f4 31168c18 9138e15a.
- 2026-12-17: Doing -> Done. Snip.Fzf.Algorithm scores fuzzy v2/v1, exact, boundary, prefix, suffix and equal matches as fzf 0.76.0 does in all three schemes
