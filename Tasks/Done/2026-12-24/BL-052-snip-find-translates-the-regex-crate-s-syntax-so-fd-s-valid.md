---
id: BL-052
title: snip find translates the regex crate's syntax so fd's valid and invalid patterns match
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-051]
touches: [Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RustRegexTranslator.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RustClassTranslator.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RustEscapes.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/TranslationBuffer.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RegexSyntaxException.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/RegexEngineException.cs, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdRegexErrorTextTests.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.Filters.UnitTests/NamePatternTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-052 — snip find translates the regex crate's syntax so fd's valid and invalid patterns match

## Goal

Every pattern fd 10.5.2's regex crate accepts is accepted by snip find, and every pattern it refuses is refused with fd's text, so the regex lines in KnownDifferences.txt can be removed.

## Context

BL-051 (ADR-0029) mapped each .NET RegexParseError kind fd also raises to fd's text. What is left is where the two engines disagree on validity, listed in Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt: fd accepts `a**`, `\pZ`, `\x{41}`, `(?U)`, `a{99999}` and .NET class-subtraction text, which .NET refuses; fd refuses `\cA`, `(?#c)`, duplicate capture names, `[a-[b]]`, `a{,3}`, `a{2`, `\b{x}`, `\12` and `[\d-z]`, which .NET accepts. NamePattern (Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs) already rewrites `(?P<` to `(?<`; extend that into a translation of the regex crate's syntax to .NET's, measured case by case against the pinned fd. Errors the translation raises itself need fd's text too (FdRegexErrorText may need a new entry point; add it to touches if so).

## Acceptance criteria

- [x] The work was done elsewhere: BL-055 and BL-056, all in `Done`.

## Notes

- 2026-12-17 (lane 1, run 1): Widened touches to the new translator files in Snip.Fd.Filters, and FdRegexErrorText.cs, FdSearch.cs and their tests in Snip.Fd: errors the translation raises need fd's text and FdSearch must dispatch on them. No other task in Doing named them.
- Design (decided, ADR-0031 still to write - "Decided by Claude under Stewart's delegation", row in Decisions/README.md): `RustRegexTranslator` (+ `RustClassTranslator`, `RustEscapes`, `TranslationBuffer`) translates the regex crate's syntax to .NET's in one left-to-right pass, keeping each output char's pattern index. It throws `RegexSyntaxException` (fd's reason + caret spans, two for duplicate names) for what fd refuses and .NET accepts, plus look-around/conditionals (so .NET's NotSupportedException now only means "automaton too large", and `NamePattern.Compile` then falls back to the backtracking engine - fd accepts a{99999}). .NET's own RegexParseException becomes `RegexEngineException` with the offset mapped back. `FdRegexErrorText.Describe(pattern, RegexSyntaxException)` writes multi-caret text; `DescribeUnsupported` and `PatternOffset` were removed. Translations: nested quantifiers wrapped in (?:), \pX -> \p{X}, \x/\u/\U fixed or braced -> \uXXXX, flags U/u/R dropped, n/# refused, spaces in {m,n} removed, nested classes united, [:alpha:] spelled out, [a-[ range end literal. Not translated (KnownDifferences line added): class set operations && -- ~~ and doubly negated nesting (NotSupportedException -> "[fd error]: snip does not yet translate ..."); also untouched: \b{start}/\</\> word boundaries, Rust script names like \p{Greek}, (?x) whitespace in classes.
- Measured against pinned fd 10.5.2 (all spans/reasons in NamePatternTests DataRows): every KnownDifferences find pattern; KnownDifferences lines 1-7 removed (line 8 lists .NET error kinds, no pattern; kept).
- State: all uncommitted (the shift stashes it). dotnet build clean; Snip.Fd.Filters.UnitTests and Snip.Fd.UnitTests all green (Measure-CodeQuality run: no failing tests).
- Left: Measure-CodeQuality.ps1 -Library Snip.Fd.Filters.UnitLibrary,Snip.Fd.UnitLibrary reports 13 members past a gate. Complexity > 10: RustRegexTranslator.TranslateEscape (22), TranslateWordBoundary (16), TranslateNext (13), TranslateFlags (12); RustClassTranslator.ReadEscape (18), TryReadAsciiClass (12) - split them (e.g. a static escape-letter lookup, a helper for flag filtering). Coverage: RustEscapes.CharacterValue lines 17-22 (\f \r \v \a in tests), ReadClass branch 90%, TranslationBuffer.PatternOffset offset<=0 branch, RegexEngineException ctor (null inner branch of `innerException?.Message` - drop the ?.), FdRegexErrorText.UnsupportedEscape/UnsupportedGroup/FirstUnsupported now reached only by the Conditional mapping - remove the look-around/escape scan from FirstUnsupported (the translator refuses those first) or test it. Then write ADR-0031, tick criteria, run fast tests, commit.

Closed by BL-928 as already done elsewhere: BL-055 and BL-056.

The criteria before that, none of them ticked:

- Each pattern listed for find in KnownDifferences.txt gives fd 10.5.2's exit code and stderr bytes, checked against the pinned binary, and its line is removed.
- Each translation has a focused unit test in Snip.Fd.Filters.UnitTests.
- Measure-CodeQuality.ps1 passes for Snip.Fd.Filters.UnitLibrary.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f128a2b0 ee7edddf 3bd4e1bd.
- 2026-12-17: Doing -> Backlog. Translator done and tests green, uncommitted; left: 6 methods past complexity 10, a few coverage gaps, ADR-0031 (see Notes)
- 2026-12-17: Backlog -> Deferred. Over its cost cap; split into BL-055 and BL-056
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5a8e1402.
- 2026-12-24: Doing -> Done. No open work: done by BL-055 and BL-056 (ADR-0395, BL-928).
