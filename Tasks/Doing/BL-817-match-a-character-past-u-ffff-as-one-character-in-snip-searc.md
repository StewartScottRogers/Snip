---
id: BL-817
title: Match a character past U+FFFF as one character in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary, Shared/RustRegex/Snip.RustRegex.UnitTests, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepOptionDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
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

- [ ] `--count-matches .`, `-o .` and `--json .` on that file, and `-c '^hello [^a]$'`, give rg 16.0.0's bytes in unit tests and one differential test.
- [ ] `-r '[$0]' .` puts the whole character in one pair of brackets, as rg does.
- [ ] `[😀-😂]` and `[^😀]` match as in rg 16.0.0 and fd 10.5.2, in unit tests.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 9adf57dc 5e091978 e4cfc2d8 db405df1.
