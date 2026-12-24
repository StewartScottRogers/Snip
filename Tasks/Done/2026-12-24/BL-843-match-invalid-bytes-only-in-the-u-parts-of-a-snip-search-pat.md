---
id: BL-843
title: Match invalid bytes only in the (?-u) parts of a snip search pattern
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-843 — Match invalid bytes only in the (?-u) parts of a snip search pattern

## Goal

In a `snip search` pattern that turns Unicode off for a part, only that part matches bytes that are not UTF-8, as in rg 16.0.0.

## Context

Found in BL-485 (ADR-0352). When `(?-u` is anywhere in a pattern, `RipgrepMatcher.MatchesBytes` lets all of it match such bytes. In rg only what the
flag holds for does: in `(?-u:\xE9).` the `.` matches no invalid byte. `InvalidTextRewriter` works on the .NET expression, where the `u` flag is gone,
so the translator (`Snip.RustRegex`) has to say where it held.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only bytes that are not UTF-8 beside (?-u) in part of a pattern show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `(?-u:.)x.` and `.(?-u:[^a])` on lines with Latin-1 bytes give rg 16.0.0's output in unit tests.
- The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only bytes that are not UTF-8 beside (?-u) in part of a pattern show it.
