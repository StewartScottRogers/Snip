---
id: BL-052
title: snip find translates the regex crate's syntax so fd's valid and invalid patterns match
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-051]
touches: [Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs, Original/Fd/Snip.Fd.Filters.UnitTests/NamePatternTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-052 — snip find translates the regex crate's syntax so fd's valid and invalid patterns match

## Goal

Every pattern fd 10.5.2's regex crate accepts is accepted by snip find, and every pattern it refuses is refused with fd's text, so the regex lines in KnownDifferences.txt can be removed.

## Context

BL-051 (ADR-0029) mapped each .NET RegexParseError kind fd also raises to fd's text. What is left is where the two engines disagree on validity, listed in Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt: fd accepts `a**`, `\pZ`, `\x{41}`, `(?U)`, `a{99999}` and .NET class-subtraction text, which .NET refuses; fd refuses `\cA`, `(?#c)`, duplicate capture names, `[a-[b]]`, `a{,3}`, `a{2`, `\b{x}`, `\12` and `[\d-z]`, which .NET accepts. NamePattern (Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs) already rewrites `(?P<` to `(?<`; extend that into a translation of the regex crate's syntax to .NET's, measured case by case against the pinned fd. Errors the translation raises itself need fd's text too (FdRegexErrorText may need a new entry point; add it to touches if so).

## Acceptance criteria

- [ ] Each pattern listed for find in KnownDifferences.txt gives fd 10.5.2's exit code and stderr bytes, checked against the pinned binary, and its line is removed.
- [ ] Each translation has a focused unit test in Snip.Fd.Filters.UnitTests.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Filters.UnitLibrary.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f128a2b0 ee7edddf 3bd4e1bd.
