---
id: BL-763
title: Match a character past U+FFFF as one character in snip view's syntax patterns
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-763 — Match a character past U+FFFF as one character in snip view's syntax patterns

## Goal

snip view -f colours a character past U+FFFF as bat 0.27.0 does where a syntax pattern matches exactly one character.

## Context

Found in BL-529 (ADR-0314): .NET matches UTF-16 code units, so `.` and a negated class take half of a surrogate pair. Rust's character literal pattern then misses `'x'` with an emoji for x, where bat colours it as a string (measured with bat 0.27.0's own src/vscreen.rs and preprocessor.rs concatenated; 18 lines of 2 MB). `OnigurumaClassReader.AnyCharacter` already spells one whole character. Writing it for every `.` and negated class would slow every pattern, so consider a second translation that `SyntaxRegex.Search` uses only when the text holds a surrogate.

## Acceptance criteria

- [ ] A Rust, C and JavaScript line each holding an emoji in a character literal or string print bat 0.27.0's bytes with -f --style=plain --theme=Dracula, and each pattern form fixed (`.`, a negated class, a negated property) has a unit test in Snip.Bat.Syntax.UnitTests.
- [ ] A text without characters past U+FFFF is matched with the pattern as it is now.
- [ ] The line about characters past U+FFFF is gone from KnownDifferences.txt.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
