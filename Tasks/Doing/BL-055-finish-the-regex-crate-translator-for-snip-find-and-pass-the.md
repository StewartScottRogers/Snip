---
id: BL-055
title: Finish the regex crate translator for snip find and pass the quality gates
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-051]
touches: [Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RustRegexTranslator.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RustClassTranslator.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RustEscapes.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/TranslationBuffer.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RegexSyntaxException.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RegexEngineException.cs, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdRegexErrorTextTests.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.Filters.UnitTests/NamePatternTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-055 — Finish the regex crate translator for snip find and pass the quality gates

## Goal

Every pattern fd 10.5.2's regex crate accepts is accepted by snip find, and every pattern it refuses is refused with fd's text, with the stashed translator passing the quality gates and committed.

## Context

The work is almost done and kept in BL-052's stash: the translator (RustRegexTranslator, RustClassTranslator, RustEscapes, TranslationBuffer), its unit tests and the KnownDifferences.txt edits; build and the Fd tests were green, and the spans and reasons were measured against pinned fd 10.5.2 (NamePatternTests DataRows). Do not redesign or re-measure it. What is left:

- Complexity past 10: RustRegexTranslator.TranslateEscape (22), TranslateWordBoundary (16), TranslateNext (13), TranslateFlags (12); RustClassTranslator.ReadEscape (18), TryReadAsciiClass (12). Split them (a static escape-letter lookup, a helper for flag filtering).
- Coverage: RustEscapes.CharacterValue lines 17-22 (test \f \r \v \a); ReadClass branch 90%; TranslationBuffer.PatternOffset offset<=0 branch; drop the `?.` in RegexEngineException's `innerException?.Message`; in FdRegexErrorText remove the look-around/escape scan from FirstUnsupported (the translator refuses those first) or test it.
- Check with `Measure-CodeQuality.ps1 -Library Snip.Fd.Filters.UnitLibrary,Snip.Fd.UnitLibrary`.

Design: the translator throws RegexSyntaxException for what fd refuses and .NET accepts; .NET's RegexParseException becomes RegexEngineException; NotSupportedException falls back to the backtracking engine. Class set operations && -- ~~ and doubly negated nesting are not translated (their KnownDifferences line stays); \b{start}, \< \>, Rust script names such as \p{Greek} and (?x) whitespace in classes are untouched. BL-056 records the ADR.

## Acceptance criteria

- [ ] Each pattern listed for find in KnownDifferences.txt at BL-052's claim gives fd 10.5.2's exit code and stderr bytes, checked against the pinned binary, and its line is removed.
- [ ] Each translation has a focused unit test in Snip.Fd.Filters.UnitTests.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Filters.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- 2026-12-17: Split from BL-052.
- Continues the stashed work of BL-052.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 74cd58e2 ee7edddf f6a6f2e2.
