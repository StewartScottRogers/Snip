---
id: BL-469
title: Quote the character in Miller's DSL lexer error as Go does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslParseException.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/DslParserTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/LexerErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-21
completed:
---
# BL-469 — Quote the character in Miller's DSL lexer error as Go does

## Goal

The DSL lexer error shows an unprintable character or a backslash escaped, as mlr 6.24.0 does.

## Context

Found in BL-177. Measured, the last stderr line of `mlr -n put 'end{print 1 X 2}'`: for X a backslash, `mlr: lexer error: lexer: unrecognized input '\\'` (two backslashes; snip data writes one); for X the characters U+0001, U+001B and U+007F, `'\x01'`, `'\x1b'` and `'\x7f'` (snip data writes U+0001 raw; the other two are not measured in snip). A backquote is shown as it is in both. `DslParseException` puts the token text in the message unescaped, and DslParserTests pins the raw U+0001, which is wrong. Measure the control characters with a short escape in Go (such as U+0007 and U+0008) and the single quote before pinning them.

## Acceptance criteria

- [ ] DslParserTests pins mlr's measured message for a backslash, U+0001, U+001B and U+007F.
- [ ] `Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/LexerErrorDifferentialTests.cs` compares the command lines above with the pinned mlr 6.24.0 and passes, and the BL-469 line is gone from KnownDifferences.txt.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0538da79 d2bd27c4 afa6a2f6.
