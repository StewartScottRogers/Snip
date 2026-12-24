---
id: BL-903
title: Repeat a special word boundary such as \b{end} as a whole
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary/RustWordBoundaries.cs, Shared/RustRegex/Snip.RustRegex.UnitTests/RustRegexTranslatorTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-903 — Repeat a special word boundary such as \b{end} as a whole

## Goal

A repetition after `\b{start}`, `\b{end}`, `\<` or `\>` repeats all of it, as in the regex crate.

## Context

Found in BL-898. `RustWordBoundaries` writes these as two parts, such as `\b(?=\w)`, and a repetition after them then holds for the second only.
`-o '\<?x'`, `'\b{start}*x'` and `'\b{end}*x'` on `xx` give two matches in rg 16.0.0 and one in `snip search`. Written as one group they give two.
`snip find` uses the same translation. `^?` and `$?` under `--crlf` had the same fault in `ExpressionRewriter`, closed by BL-898.

## Acceptance criteria

- [ ] `\<?x`, `\b{start}*x` and `\b{end}*x` each match twice in `xx`, in unit tests of `RustRegexTranslator`.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
