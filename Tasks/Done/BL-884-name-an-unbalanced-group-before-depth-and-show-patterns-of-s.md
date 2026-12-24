---
id: BL-884
title: Name an unbalanced group before depth and show patterns of several lines in snip search as rg does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RegexErrorText.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Shared/RustRegex, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepErrorDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-884 — Name an unbalanced group before depth and show patterns of several lines in snip search as rg does

## Goal

`snip search` names an unbalanced group before the depth of a pattern, and shows a pattern with line feeds as rg 16.0.0 does.

## Context

Found in BL-871 (ADR-0373), which could not change the matcher because BL-506 held it. Measured on rg 16.0.0: 300 opened groups with 299 or 301 closed give `unclosed group` or `unopened group`; `snip search` gives the error of depth, because `RipgrepMatcher.TranslateRust` asks `PatternLimits.TooDeep` alone. An error in a pattern with a line feed shows numbered lines between two rules of 79 `~`; `RegexErrorText` shows one line. `RustPattern.FindNestingRefusal` (or the same answer from a `RustPattern` already read) and `PatternExcerpt.Show` in `Snip.RustRegex` give both, and `snip find` uses them. With both ports on one refusal, `RustRegexTranslator.Translate` can refuse groups itself as it does classes.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only which of two errors is named, and how it is laid out, differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Differential tests of `snip search` with 300 opened groups and 299 or 301 closed, and with an invalid and a too deep pattern of several lines (`-U` and without), match rg in exit code, standard output and standard error.
- ADR-0373's consequences say what remains.
- The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only which of two errors is named, and how it is laid out, differs.
