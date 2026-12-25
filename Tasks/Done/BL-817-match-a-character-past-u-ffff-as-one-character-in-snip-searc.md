---
id: BL-817
title: Match a character past U+FFFF as one character in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary, Shared/RustRegex/Snip.RustRegex.UnitTests, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepOptionDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0431-snip-search-puts-one-surrogate-in-the-place-of-a-character-past-u-ffff.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-817 — Match a character past U+FFFF as one character in snip search

## Goal

`.`, a negated class and a negated property match a character past U+FFFF once in `snip search`, as in rg 16.0.0.

## Context

Found in BL-484. .NET matches UTF-16 code units, so `.` takes half of a surrogate pair. On a file holding `hello \u{1F600}` and `hello`,
`rg --count-matches . f` prints 12 and `snip search` 13, and `--json` gives an extra empty submatch before the emoji. The lines printed are the
same there. In a class it is worse: `[😀]` matches either half of the character, and `[😀-😂]` is refused as a range in reverse order, where rg
searches (`RustClassTranslator` in `Shared/RustRegex`, which `snip find` uses too; until BL-485 both ended with an exception). BL-763 is the same problem in `snip view`, with thoughts on doing it without slowing text that has no such character.

## Acceptance criteria

- [x] `--count-matches .`, `-o .` and `--json .` on that file, and `-c '^hello [^a]$'`, give rg 16.0.0's bytes in unit tests and one differential test.
- [x] `-r '[$0]' .` puts the whole character in one pair of brackets, as rg does.
- [x] `[😀-😂]` and `[^😀]` match as in rg 16.0.0 and fd 10.5.2, in unit tests.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` gained the new ADR, its index row and two lines in `KnownDifferences.txt`.
- One surrogate stands for each such character in the text and in an expression of its own, so neither grows and .NET's linear engine stays (ADR-0431).
  A class that names such a character is written as surrogate pairs, for `snip find`.
- 11,000 random patterns, 5,000 of them on lines with bytes that are not UTF-8 too, gave rg 16.0.0's matches, apart from empty matches between the bytes
  of a character and `\B`, both in `KnownDifferences.txt`.
- BL-841 looks answered: BL-755 made the last of `-w` and `-x` win.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 9adf57dc 5e091978 e4cfc2d8 db405df1.
- 2026-12-24: Doing -> Done. snip search matches a character past U+FFFF once, and classes that name one match as in rg and fd.
