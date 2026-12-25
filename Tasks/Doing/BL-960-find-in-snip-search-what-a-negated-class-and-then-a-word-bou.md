---
id: BL-960
title: Find in snip search what a negated class and then a word boundary match
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-936]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests]
requirement: none
created: 2026-12-25
completed:
---
# BL-960 — Find in snip search what a negated class and then a word boundary match

## Goal

`snip search` finds a match of a negated class repeated before `\b`, such as `[^a-z]+\b-`, where rg 16.0.0 finds it.

## Context

Found in BL-936 with random patterns; it was so before that task. On the line `aa 12-x`, `rg -on '[^a-z]+\b-'` prints `1: 12-`, and snip prints the
whole line, `1:aa 12-x`: .NET's linear engine says that the line matches, and the one that backtracks finds no match in it. `[^a-z]+?\b-` and
`[[:^alpha:]]+\b{start}` do the same. It looks as if .NET never gives back a character of the repetition when `\b` follows it, which is only right for a
class that holds nothing but word characters or nothing but others; this was not checked in .NET itself.

`snip find` only asks whether a name matches, mostly with the linear engine, so it is likely not concerned.

## Acceptance criteria

- [ ] `-on` with `[^a-z]+\b-`, `[^a-z]+?\b-` and `[[:^alpha:]]+\b{start}` on `aa 12-x` gives rg 16.0.0's output in a differential test.
- [ ] A search for `\w+\b` on a large file takes no longer than before, within what a second run differs.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: c9e2cb1c 14f1ad5c af55b009.
