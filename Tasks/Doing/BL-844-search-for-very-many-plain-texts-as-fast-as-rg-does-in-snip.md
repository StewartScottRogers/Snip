---
id: BL-844
title: Search for very many plain texts as fast as rg does in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-844 — Search for very many plain texts as fast as rg does in snip search

## Goal

`snip search -F -f` with a million words takes seconds and not a minute.

## Context

Found in BL-485. Each line of the file becomes one choice in a single .NET expression. On a computer busy with other work, a file of 100,000 words took
about 10 s with 220 MB, and one of 1,000,000 words 60 s with 1.4 GB; rg 16.0.0 took 4 s for the million. rg takes such a list whatever
`--regex-size-limit` says, so `snip search` does too (ADR-0352). `SearchValues<string>` in the base class library may do for the case-sensitive case
without `-w` and `-x`, but rg reports the first text of the list that matches at a position, not the longest: measure before choosing.

## Acceptance criteria

- [ ] A file of 1,000,000 different words with `-F -f` is searched in at most a quarter of the time and memory taken before, both measured and written under Notes.
- [ ] The matches are those of the single expression, in a unit test with texts that start with one another.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 936cee71 9a3a997f db405df1.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 936cee71 9a3a997f db405df1.
