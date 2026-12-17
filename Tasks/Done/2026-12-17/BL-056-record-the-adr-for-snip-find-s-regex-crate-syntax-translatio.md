---
id: BL-056
title: Record the ADR for snip find's regex crate syntax translation
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-051, BL-055]
touches: [Documentation/Planning/Decisions]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-056 — Record the ADR for snip find's regex crate syntax translation

## Goal

An ADR records how snip find translates the regex crate's syntax to .NET's and why.

## Context

Split from BL-052; BL-055 lands the translator. BL-052's Notes call it ADR-0031 (take the next free number). The design is in the code of Original/Fd/Snip.Fd.Filters.UnitLibrary (RustRegexTranslator, RustClassTranslator, RustEscapes, TranslationBuffer, RegexSyntaxException, RegexEngineException): one left-to-right pass keeping each output character's pattern index; RegexSyntaxException for what fd refuses and .NET accepts, with caret spans; RegexEngineException for .NET's parse errors with the offset mapped back; NotSupportedException falling back to the backtracking engine. State what is not translated, as the code and KnownDifferences.txt have it then.

## Acceptance criteria

- [x] A new ADR under Documentation/Planning/Decisions/, marked "Decided by Claude under Stewart's delegation", describes the translation, its error paths and what is not translated, each true of the code.
- [x] Documentation/Planning/Decisions/README.md has one row for it.

## Notes

- 2026-12-17: Split from BL-052.
- 2026-12-17: Wrote ADR-0031 from the code as BL-055 landed it (RustRegexTranslator, RustClassTranslator, RustEscapes, RustWordBoundaries, TranslationBuffer, NamePattern, FdSearch) and KnownDifferences.txt; BL-052's note that \b{start}, \< and \> stay untranslated is out of date - BL-055 translates them. Docs only, no .cs changed, so no build was needed.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: eb10a7f8 0eaebf5a.
- 2026-12-17: Doing -> Done. ADR-0031 records snip find's regex crate syntax translation, its error paths and what it leaves untranslated
