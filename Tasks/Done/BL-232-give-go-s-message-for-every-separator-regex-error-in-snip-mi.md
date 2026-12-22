---
id: BL-232
title: Give Go's message for every separator regex error in Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/GoRegex.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/GoRegexSyntax.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/GoRegexPiece.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/GoRegexClassNames.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/GoRegexTests.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/GoRegexSyntaxTests.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/GoRegexPieceTests.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/GoRegexClassNamesTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/SeparatorRegexErrorDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0088-miller-formats-read-text-and-split-separators-as-measured.md]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-232 — Give Go's message for every separator regex error in Snip.Miller.Formats

## Goal

Every --ifs-regex and --ips-regex pattern that Go's regexp package rejects gives mlr 6.24.0's own message (mlr: error parsing regexp: ...) from snip data, not .NET's description.

## Context

Found in BL-180 (ADR-0088). GoRegex.Compile maps four .NET RegexParseError codes to Go's text (missing closing ), missing closing ], unexpected ), missing argument to repetition operator); every other parse error keeps the prefix with .NET's message. Measure each other Go error with the pinned mlr (mlr --idkvp --ifs-regex PATTERN cat): invalid escape sequence, invalid character class range, invalid nested repetition operator, invalid repeat count, trailing backslash, invalid or unsupported Perl syntax, and the part of the pattern Go quotes for each. Also check that a pattern .NET accepts but Go rejects (lookarounds, backreferences) gives Go's message. BCL only.

## Acceptance criteria

- [x] Each Go regexp error kind reachable from a separator pattern gives mlr 6.24.0's measured message, pinned by a unit test in GoRegexTests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- `GoRegexSyntax` reads the pattern as Go's parser does before .NET compiles it, in place of the table of .NET error codes. `touches` gained its three files, their tests, a differential test and ADR-0088, whose regex rule changed; no task in Doing touched them.
- About 150 patterns measured on mlr 6.24.0 (built with Go 1.26.10): two kinds the task did not list, `expression nests too deeply` and `expression too large`, are reachable and pinned. This Go refuses every multi-word script (`\p{Old_Italic}`), however it is written, and the scripts added in Unicode 16 and 17.
- The DSL's regex functions and the regex verbs need the same check (`sub("abc","(?=a)","x")` gives `xabc` in snip and an error in mlr): BL-490, which also covers patterns Go accepts and .NET refuses.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 88bea26f 960668a0.
- 2026-12-22: Doing -> Done. every separator regex Go refuses is refused with mlr 6.24.0's own message
