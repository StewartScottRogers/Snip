---
id: BL-051
title: snip find prints fd's text for the regex errors FdRegexErrorText does not map yet
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-047]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Original/Fd/Snip.Fd.UnitTests/FdRegexErrorTextTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-051 — snip find prints fd's text for the regex errors FdRegexErrorText does not map yet

## Goal

Every regex error `snip find` can raise prints fd 10.5.2's own `regex parse error:` text, not .NET's message, or is recorded as a kept difference.

## Context

BL-047 (ADR-0026) maps six `RegexParseError` kinds in `FdRegexErrorText`; any other kind falls back to `[fd error]: ` plus .NET's message. Known gaps, measured with the pinned fd: look-around (`(?=a)`) — fd prints `error: look-around, including look-ahead and look-behind, is not supported` with a caret under `(?=`, while .NET's NonBacktracking engine throws a `NotSupportedException` (so `FdSearch.DescribeError` needs to handle it too); `a**` — fd accepts it as a valid pattern, .NET rejects it (`NestedQuantifiersNotParenthesized`); patterns holding `(?P<` fall back because `NamePattern` rewrites them and shifts .NET's offset. Measure each remaining `RegexParseError` kind against the pinned fd before pinning its text.

## Acceptance criteria

- [x] Look-around patterns print fd 10.5.2's bytes on stderr and exit 1, checked against the pinned binary.
- [x] Each other `RegexParseError` kind is either mapped to fd's measured text with a focused unit test, or listed in KnownDifferences.txt.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Measured every .NET `RegexParseError` kind against the pinned fd 10.5.2 on Windows (smallest pattern per kind), plus .NET NonBacktracking's `NotSupportedException` cases. Decision recorded in ADR-0028.
- `FdRegexErrorText` now maps 28 kinds; `DescribeUnsupported` scans the pattern for the first look-around, backreference, `\c` escape or conditional (`FdSearch.DescribeError` routes a `NotSupportedException` to it). `(?P<` patterns no longer fall back: `PatternOffset` translates .NET's offset past each rewritten `(?P<`.
- Checked end to end: 16 patterns (look-around of each kind, ranges, escapes, capture names, flags, `(?P<n`, decimal overflow, conditionals, backreferences) give fd's exit code and stderr bytes exactly.
- Validity differences (fd accepts what .NET refuses, and the reverse) and the three kinds no pattern reaches in both engines are listed in KnownDifferences.txt (new file); filed BL-052 to translate the regex crate's syntax and remove them.
- Found on the way: fd on Windows quotes a missing search path with doubled backslashes; filed BL-053.
- Measure-CodeQuality.ps1 for Snip.Fd.UnitLibrary: 100% line, 100% branch, 0 failing members (Flags split to stay under complexity 10). Platform-neutral: the tests use only in-memory patterns and a temp directory.
## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e159d158 fdf16067 245868ff.
- 2026-12-17: Doing -> Done. snip find prints fd 10.5.2's regex parse error text for look-around and every RegexParseError kind fd also raises; validity differences listed in KnownDifferences.txt
