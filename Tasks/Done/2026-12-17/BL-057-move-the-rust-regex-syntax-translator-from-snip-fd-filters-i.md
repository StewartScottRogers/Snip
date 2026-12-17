---
id: BL-057
title: Move the Rust regex syntax translator from Snip.Fd.Filters into a shared Snip.RustRegex library
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/RustRegex, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdRegexErrorTextTests.cs, Directory.Build.props, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-057 — Move the Rust regex syntax translator from Snip.Fd.Filters into a shared Snip.RustRegex library

## Goal

The translation of the Rust `regex` crate's syntax to .NET's, now in Snip.Fd.Filters, lives in a new shared library, Shared/RustRegex/Snip.RustRegex.UnitLibrary, used by fd and ready for ripgrep's matcher.

## Context

ADR-0004 (one upstream never references another; code two ports need goes in Shared/), ADR-0031 (the translation), ADR-0026 and ADR-0029 (regex error text). ripgrep 16.0.0 uses the same `regex` crate syntax as fd (Documentation/Product/Upstreams/Ripgrep.md). Move RustRegexTranslator, RustClassTranslator, RustEscapes, RustWordBoundaries, TranslationBuffer and RegexSyntaxException, with their tests, out of Original/Fd/Snip.Fd.Filters.UnitLibrary; keep fd's own error wording (FdRegexErrorText) in fd. Use the new-project skill. A shared layer change, so it runs on its own.

## Acceptance criteria

- [x] Shared/RustRegex/Snip.RustRegex.UnitLibrary and Snip.RustRegex.UnitTests exist, are in Snip.slnx under the Shared folder, and hold the translator types moved from Snip.Fd.Filters with their tests.
- [x] Snip.Fd.Filters references Snip.RustRegex and no longer holds its own copy of the translator; every existing fd unit and differential test still passes.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Delivered directly rather than through the full /feature stages: a move with no new behaviour.
- The six types moved with `git mv` to namespace `Snip.RustRegex`. `RustRegexTranslator`, `TranslationBuffer` and `RustEscapes` are public now, because NamePattern in another assembly calls `Translate`, reads the buffer, and uses `RustEscapes.CodePointLetters` and `ReadCodePoint` for smart case. The rest stay internal. Doc comments now say "the Rust regex crate" instead of "fd's regex crate".
- Tests: the translator's syntax, refusal, duplicate-name and set-operation cases moved from NamePatternTests to `RustRegexTranslatorTests` and test `Translate` directly. `TranslationBufferTests` moved too. NamePatternTests keeps one case for each path NamePattern owns: the a{99999} backtracking fallback, a refusal passing through, wrapping NotSupportedException, and the .NET offset mapping.
- Widened touches: `Directory.Build.props` (the ADR-0004 isolation target now counts Snip.RustRegex.UnitLibrary as a shared layer), and `FdSearch.cs` and `FdRegexErrorTextTests.cs`, which each need a `using Snip.RustRegex;`. No task in Doing on origin/work/dark-factory names them: BL-020 and BL-021 are intakes.
- Measured: Snip.RustRegex.UnitLibrary has 100% line and 100% branch coverage over 70 members, 0 failing, worst CRAP 10. Snip.Fd.Filters has 0 failing members. Snip.Fd.UnitLibrary has one failing member that this task did not cause: the uncovered `() => !Console.IsOutputRedirected` lambda in FdSearch's public constructor, from BL-045. It is filed as BL-068.
- Fast tests are green: Snip.RustRegex.UnitTests 128, Snip.Fd.Filters.UnitTests 227. The fd integration and differential tests pass against the pinned fd: Conformance.Fd 31, Fd.Exec 6. The change is platform-neutral: string translation only, with no paths.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0ded0f8b b7f64c09 5970ef41.
- 2026-12-17: Doing -> Done. The Rust regex translator lives in the shared Snip.RustRegex library, used by fd's NamePattern and ready for ripgrep
