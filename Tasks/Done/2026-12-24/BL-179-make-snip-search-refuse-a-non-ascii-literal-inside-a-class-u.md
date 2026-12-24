---
id: BL-179
title: Make snip search refuse a non-ASCII literal inside a class under --no-unicode as rg 16.0.0 does
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/ExpressionRewriter.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RegexErrorText.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/ExpressionRewriterTests.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/RipgrepMatcherTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-179 — Make snip search refuse a non-ASCII literal inside a class under --no-unicode as rg 16.0.0 does

## Goal

`snip search --no-unicode '[é]e'` fails with rg 16.0.0's "Unicode not allowed here" regex parse error and exit 2, as rg does.

## Context

Found in BL-073 (ADR-0078). Measured with rg 16.0.0: `rg --no-unicode -i '[é]e' file` prints
`rg: regex parse error:` / `    (?:[é]e)` / `        ^` / `error: Unicode not allowed here` on stderr and exits 2;
the same for `[ée]` and `[^ée]` (caret under the first non-ASCII member). Snip accepts the pattern. The error
text goes through `RegexErrorText`/`RipgrepPatternException` in Snip.Ripgrep.Matcher.UnitLibrary. Measure the exact
bytes (caret column, with and without -i) with the pinned rg before pinning them.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a literal outside ASCII in a class together with --no-unicode shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests in Snip.Ripgrep.Matcher.UnitTests pin rg 16.0.0's error text for `--no-unicode '[é]e'` and `--no-unicode '[^ée]'`, measured with the pinned binary.
- Snip.Ripgrep.Matcher.UnitLibrary meets the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-17: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a literal outside ASCII in a class together with --no-unicode shows it.
