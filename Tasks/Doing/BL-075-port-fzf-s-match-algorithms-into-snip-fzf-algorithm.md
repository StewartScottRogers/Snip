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
completed:
---
# BL-075 — Port fzf's match algorithms into Snip.Fzf.Algorithm

## Goal

Snip.Fzf.Algorithm scores a candidate against a pattern exactly as fzf 0.76.0 does: fuzzy v1 and v2, exact, prefix, suffix and equal matches, with fzf's bonuses, gap penalties and match positions.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate src/algo/algo.go (and src/algo/normalize.go for latin normalisation, off with --literal). The scoring schemes default, path and history change the bonuses. Case sensitivity and normalisation are inputs, not decided here. Query (BL-077) and Filter (BL-078) build on this API, so keep it a small public surface: a match function returning score and positions or no match.

## Acceptance criteria

- [ ] Snip.Fzf.Algorithm.UnitLibrary exposes fuzzy (v2, falling back to v1 as fzf does), exact, prefix, suffix and equal match functions returning fzf's score and positions, or no match.
- [ ] The bonuses and penalties of the default, path and history schemes match fzf 0.76.0's constants; unit tests pin scores for inputs from the measurements in Fzf.md (for example query rs against src/main.rs and src/sub/lib.rs under --scheme=path ranks src/sub/lib.rs first).
- [ ] Case-insensitive and latin-normalised matching are covered, normalisation switchable off.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Algorithm.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 10099c26 acdae0f4 31168c18 9138e15a.
