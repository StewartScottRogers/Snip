---
id: BL-828
title: Refuse a bad --pre-glob in snip search even when no --pre runs, before any later error
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/MatcherBuilder.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepRun.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepRunTests.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing/PreprocessedInputOpener.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepPreprocessorGlobDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-828 — Refuse a bad --pre-glob in snip search even when no --pre runs, before any later error

## Goal

`snip search` refuses an invalid `--pre-glob` value whenever rg 16.0.0 does, and names it before the errors rg finds later.

## Context

Found in BL-576, which made `PreprocessorGlobs` read each value as rg does. The values are still parsed only when `--pre` or `-z`
opens files (`MatcherBuilder.BuildOpener`), after the pattern is compiled and the `--pre` program found. Measured on rg 16.0.0, each
of these exits 2 with `rg: error parsing glob '[': unclosed character class; missing ']'`:

- `--pre-glob "[" plain n`, with no `--pre`: snip searches and exits 0. With `--no-pre` or `--files`, too. (With `-z` snip already refuses it.)
- `--pre P --pre-glob "[" "(" n`: snip names the pattern error.
- `--pre nosuchprog --pre-glob "[" plain n`: snip says the program was not found (Windows).

An invalid `-g` is named before an invalid `--pre-glob`, by both.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only an invalid glob whose option has no effect shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests in Snip.Ripgrep.UnitTests show rg's text and exit code 2 for `--pre-glob [` without `--pre`, with `-z`, with `--no-pre` and with `--files`.
- Unit tests show that error printed rather than the pattern's or the missing program's, and an invalid `-g` printed rather than it.
- RipgrepPreprocessorGlobDifferentialTests compares these command lines with rg, and passes.
- Measure-CodeQuality.ps1 passes for Snip.Ripgrep.UnitLibrary and Snip.Ripgrep.Searcher.UnitLibrary.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only an invalid glob whose option has no effect shows it.
