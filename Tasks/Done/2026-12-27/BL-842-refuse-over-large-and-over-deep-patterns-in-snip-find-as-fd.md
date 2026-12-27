---
id: BL-842
title: Refuse over-large and over-deep patterns in snip find as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Shared/RustRegex/Snip.RustRegex.UnitLibrary, Shared/RustRegex/Snip.RustRegex.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-26
---
# BL-842 — Refuse over-large and over-deep patterns in snip find as fd does

## Goal

A pattern that fd 10.5.2 refuses for its size or depth is refused by `snip find` in fd's words, without being compiled first.

## Context

Found in BL-485, which did this for `snip search` (ADR-0352). fd takes the regex crate's own limits: measured, `fd '\w{190}'` runs, and
`fd '\w{215}'` and `fd '\w{500}{5}'` exit 1 with `[fd error]: Compiled regex exceeds size limit of 10485760 bytes.` and the note on
`--fixed-strings`. 300 nested groups exit 1 with `exceed the maximum number of nested parentheses/brackets (250)`. `snip find` compiles all of
these with .NET, which costs time and memory for a hostile pattern, also through the MCP server; only nested classes are refused.
`RustPattern` and `RustCompiledSize` in `Snip.RustRegex.Structure` give the depth and the size; `NamePattern` is where fd's patterns are built. Measure the
flags fd reads a pattern with first (`-i`, smart case, `.` and line feeds, `--and`, `--exclude`), because they change the size.

## Acceptance criteria

- [x] The command lines in Context give fd 10.5.2's stderr and exit code in unit tests.
- [x] A pattern refused is not passed to .NET, and refusing `((a{1000}){1000}){1000}` and 100,000 nested groups takes less than a second in a unit test.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- BL-871 did the depth (ADR-0373): `NamePattern` refuses it before .NET compiles, in fd's words. The size remains.
- Size done (ADR-0486). `touches` widened: the refusal's text is written in Snip.Fd.UnitLibrary; RustCompiledSize had to leave captures out for fd, and RustPatternReader was made quicker for the 1-second criterion. No task in Doing named them.
- A pattern past the limit is not given to .NET, so a syntax error only .NET finds in it (such as an unclosed group) is not named: the size is. fd names the syntax first; noted only.
- Found, noted only in KnownDifferences.txt: near the limit the estimate can differ from fd; `a(?` is refused with another reason than fd's.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 2021dbbe 110ea467 db405df1.
- 2026-12-26: Doing -> Done. snip find refuses a pattern past fd's size limit in fd's words before .NET is given it (ADR-0486).
