---
id: BL-505
title: Refuse Unicode classes and keep the Kelvin sign and long s out of classes under --no-unicode in snip search
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-486]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-505 — Refuse Unicode classes and keep the Kelvin sign and long s out of classes under --no-unicode in snip search

## Goal

`snip search --no-unicode` treats Unicode classes and the case partners of k and s inside a class as rg 16.0.0 does.

## Context

Found in BL-486, measured on rg 16.0.0: `--no-unicode "\pL"` and `--no-unicode "\p{Greek}"` print a regex parse error with `error: Unicode not allowed here` and exit 2; snip searches for the first and says `Unicode property not found` for the second. `--no-unicode -oi "[k]"` and `"[[:alpha:]]+"` do not match the Kelvin sign (U+212A), which snip matches, because `ExpressionRewriter` holds k and s to ASCII only outside a class. BL-179 covers a non-ASCII literal in a class, which gives the same error text: do them together if both are open.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only classes of non-ASCII characters together with --no-unicode show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Each command line in Context gives rg 16.0.0's output, error text and exit code in a unit test.
- The KnownDifferences.txt line tagged BL-505 is removed.
- The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only classes of non-ASCII characters together with --no-unicode show it.
