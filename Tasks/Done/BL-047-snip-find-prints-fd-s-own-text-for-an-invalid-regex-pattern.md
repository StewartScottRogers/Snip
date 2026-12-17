---
id: BL-047
title: snip find prints fd's own text for an invalid regex pattern
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Original/Fd/Snip.Fd.UnitTests/FdRegexErrorTextTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-047 — snip find prints fd's own text for an invalid regex pattern

## Goal

An invalid regex pattern makes `snip find` print fd 10.5.2's own error text (`[fd error]: regex parse error:` with the pattern, a caret, the reason and fd's Note), not .NET's message.

## Context

BL-010's `FdSearch.RunAsync` writes `[fd error]: ` plus the FormatException message, exit 1 (ADR-0024). Measure fd's text for each regex error kind before pinning it; any kind kept different goes in KnownDifferences.txt.

## Acceptance criteria

- [x] `snip find '('` prints fd 10.5.2's bytes on stderr and exits 1, checked against the pinned binary.
- [x] A focused unit test pins the text; Measure-CodeQuality.ps1 passes.

## Notes

- New `FdRegexErrorText` (Snip.Fd.UnitLibrary) maps six .NET `RegexParseError` kinds to the regex crate's reason and caret span, measured with the pinned fd 10.5.2: unclosed group, unopened group, unclosed character class, repetition operator missing expression, unrecognized escape sequence, reversed repetition range. `FdSearch` prints it for a `RegexParseException`; any other error keeps `[fd error]: ` plus .NET's message. Decision in ADR-0025.
- `touches` widened to the new `FdRegexErrorText.cs` and its `FdRegexErrorTextTests.cs` (new files no other task names).
- Checked byte for byte (stdout, stderr, exit code) against the pinned fd.exe for `(`, `ab(cd`, `)`, `[a`, `a{2,1}`, `*a`, `a\q`: all identical, exit 1.
- Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary: 0 failing members. Full build clean, fast tests green.
- Platform: the tests only compile regexes and use a temp directory; the text has no paths, so it is the same on Linux and macOS.
- Unmapped kinds (look-around, `a**` which fd accepts, `(?P<` patterns) are left to BL-051 rather than listed in KnownDifferences.txt now, since BL-051 measures and maps or records each.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2867f613 f374a641.
- 2026-12-17: Doing -> Done. snip find prints fd 10.5.2's own regex parse error text for the common invalid patterns
