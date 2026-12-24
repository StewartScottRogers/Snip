---
id: BL-885
title: Refuse snip search -P patterns with more than 250 groups in one another as PCRE2 does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-885 — Refuse snip search -P patterns with more than 250 groups in one another as PCRE2 does

## Goal

`snip search -P` refuses groups nested more than 250 deep in PCRE2's words.

## Context

Found in BL-871. rg 16.0.0 exits 2 for `-P` with 300 groups in one another: `rg: PCRE2: error compiling pattern at offset 253: parentheses are too deeply nested`; with 300 `(?=` the offset is 753 for 8,000 of them. `snip search -P` searches. 100,000 groups did not end the process, measured under limits of memory and time.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: no ordinary pattern nests 250 groups, and more were measured to do no harm. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test gives rg 16.0.0's output, error text and exit code for groups and look-aheads at the last depth accepted and one level deeper, measured first.
- The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): no ordinary pattern nests 250 groups, and more were measured to do no harm.
