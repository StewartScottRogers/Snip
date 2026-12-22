---
id: BL-232
title: Give Go's message for every separator regex error in Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/GoRegex.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/GoRegexTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-232 — Give Go's message for every separator regex error in Snip.Miller.Formats

## Goal

Every --ifs-regex and --ips-regex pattern that Go's regexp package rejects gives mlr 6.24.0's own message (mlr: error parsing regexp: ...) from snip data, not .NET's description.

## Context

Found in BL-180 (ADR-0088). GoRegex.Compile maps four .NET RegexParseError codes to Go's text (missing closing ), missing closing ], unexpected ), missing argument to repetition operator); every other parse error keeps the prefix with .NET's message. Measure each other Go error with the pinned mlr (mlr --idkvp --ifs-regex PATTERN cat): invalid escape sequence, invalid character class range, invalid nested repetition operator, invalid repeat count, trailing backslash, invalid or unsupported Perl syntax, and the part of the pattern Go quotes for each. Also check that a pattern .NET accepts but Go rejects (lookarounds, backreferences) gives Go's message. BCL only.

## Acceptance criteria

- [ ] Each Go regexp error kind reachable from a separator pattern gives mlr 6.24.0's measured message, pinned by a unit test in GoRegexTests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 88bea26f 960668a0.
