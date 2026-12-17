---
id: BL-077
title: Port fzf's extended search syntax into Snip.Fzf.Query
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-075]
touches: [Original/Fzf/Snip.Fzf.Query.UnitLibrary, Original/Fzf/Snip.Fzf.Query.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-077 — Port fzf's extended search syntax into Snip.Fzf.Query

## Goal

Snip.Fzf.Query parses an fzf query into its extended-search terms and matches a candidate against them, as fzf 0.76.0 does.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate src/pattern.go. Terms are space-separated and ANDed; | ORs neighbouring terms; ' exact, ^ prefix, $ suffix, ! inverse (and !' ^ $ combinations), a backslash-escaped space is literal. -e/--exact flips fuzzy and exact for plain terms; +x/--no-extended treats the query as one fuzzy term. Smart case: a term with an upper-case letter matches case-sensitively. Matches go through Snip.Fzf.Algorithm (BL-075); --nth restricts which fields are matched (field splitting by --delimiter or AWK-style). Measured cases are in Fzf.md's Filter mode table.

## Acceptance criteria

- [ ] A query parses into fzf's term sets: fuzzy, exact, prefix, suffix, equal, inverse and OR groups, with escaped spaces, under extended, exact and no-extended modes.
- [ ] Smart, ignore and respect case behave as measured (main matches Main.go and src/main.rs; Main matches only Main.go; +i main matches only src/main.rs).
- [ ] Matching a candidate returns fzf's total score and positions, or no match; inverse terms and OR groups match the Filter mode table in Fzf.md.
- [ ] Field splitting for --nth with -d and AWK-style default is covered (-n 2 -d / with query m matches src/main.rs and docs/readme.md).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Query.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2c1d40c1 c90fd194 6cb3c00d 97fb6b54 a26ad799.
