---
id: BL-057
title: Move the Rust regex syntax translator from Snip.Fd.Filters into a shared Snip.RustRegex library
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/RustRegex, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
# BL-057 — Move the Rust regex syntax translator from Snip.Fd.Filters into a shared Snip.RustRegex library

## Goal

The translation of the Rust `regex` crate's syntax to .NET's, now in Snip.Fd.Filters, lives in a new shared library, Shared/RustRegex/Snip.RustRegex.UnitLibrary, used by fd and ready for ripgrep's matcher.

## Context

ADR-0004 (one upstream never references another; code two ports need goes in Shared/), ADR-0031 (the translation), ADR-0026 and ADR-0029 (regex error text). ripgrep 16.0.0 uses the same `regex` crate syntax as fd (Documentation/Product/Upstreams/Ripgrep.md). Move RustRegexTranslator, RustClassTranslator, RustEscapes, RustWordBoundaries, TranslationBuffer and RegexSyntaxException, with their tests, out of Original/Fd/Snip.Fd.Filters.UnitLibrary; keep fd's own error wording (FdRegexErrorText) in fd. Use the new-project skill. A shared layer change, so it runs on its own.

## Acceptance criteria

- [ ] Shared/RustRegex/Snip.RustRegex.UnitLibrary and Snip.RustRegex.UnitTests exist, are in Snip.slnx under the Shared folder, and hold the translator types moved from Snip.Fd.Filters with their tests.
- [ ] Snip.Fd.Filters references Snip.RustRegex and no longer holds its own copy of the translator; every existing fd unit and differential test still passes.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0ded0f8b b7f64c09 5970ef41.
