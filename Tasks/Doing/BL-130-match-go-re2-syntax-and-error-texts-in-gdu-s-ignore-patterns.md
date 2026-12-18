---
id: BL-130
title: Match Go RE2 syntax and error texts in gdu's ignore patterns (Snip.Gdu.Scanner Filters)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-084]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/IgnoredDirectoryPatternFilter.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters/IgnoredDirectoryPatternFilterTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-130 — Match Go RE2 syntax and error texts in gdu's ignore patterns (Snip.Gdu.Scanner Filters)

## Goal

gdu's --ignore-dirs-pattern, --ignore-from and --ignore-from-gitignore patterns are read with Go RE2's syntax, and an invalid one gives gdu's own `error parsing regexp: ...` text.

## Context

BL-084 compiles the patterns with .NET's `Regex` (`IgnoredDirectoryPatternFilter`), so an invalid pattern's message is `error parsing regexp: ` followed by .NET's wording, not Go's; measured with gdu 6.0.0: `gdu -npa -I ( t` gives `Error: error parsing regexp: missing closing ): `(`` and exit 1. RE2 also differs from .NET in places (no backreferences or lookaround, `(?P<name>...)`, `\z` and `$` semantics, Unicode classes). Translate Go RE2 syntax into an equivalent .NET pattern (or validate it as RE2 does) and give Go's error texts (regexp/syntax's ErrorCode strings). Go's source is BSD licensed; record that before reading it (ADR-0003).

## Acceptance criteria

- [ ] Unit tests pin gdu's message for a missing `)`, a missing `]`, an invalid escape and a backreference, each measured with gdu 6.0.0.
- [ ] A pattern .NET accepts but RE2 refuses (such as a backreference or a lookahead) is refused with Go's message.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 94e02a09 d0143866 b6b5ead5.
