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
completed:
---
# BL-051 — snip find prints fd's text for the regex errors FdRegexErrorText does not map yet

## Goal

Every regex error `snip find` can raise prints fd 10.5.2's own `regex parse error:` text, not .NET's message, or is recorded as a kept difference.

## Context

BL-047 (ADR-0026) maps six `RegexParseError` kinds in `FdRegexErrorText`; any other kind falls back to `[fd error]: ` plus .NET's message. Known gaps, measured with the pinned fd: look-around (`(?=a)`) — fd prints `error: look-around, including look-ahead and look-behind, is not supported` with a caret under `(?=`, while .NET's NonBacktracking engine throws a `NotSupportedException` (so `FdSearch.DescribeError` needs to handle it too); `a**` — fd accepts it as a valid pattern, .NET rejects it (`NestedQuantifiersNotParenthesized`); patterns holding `(?P<` fall back because `NamePattern` rewrites them and shifts .NET's offset. Measure each remaining `RegexParseError` kind against the pinned fd before pinning its text.

## Acceptance criteria

- [ ] Look-around patterns print fd 10.5.2's bytes on stderr and exit 1, checked against the pinned binary.
- [ ] Each other `RegexParseError` kind is either mapped to fd's measured text with a focused unit test, or listed in KnownDifferences.txt.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e159d158 fdf16067 245868ff.
