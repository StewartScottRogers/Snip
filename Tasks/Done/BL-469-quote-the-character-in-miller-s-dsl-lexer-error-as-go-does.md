---
id: BL-469
title: Quote the character in Miller's DSL lexer error as Go does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslParseException.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/GoStringQuoting.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/GoStringQuotingTests.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/DslParserTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/LexerErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0282-a-snip-data-run-changes-its-own-copy-of-the-environment.md]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-469 — Quote the character in Miller's DSL lexer error as Go does

## Goal

The DSL lexer error shows an unprintable character or a backslash escaped, as mlr 6.24.0 does.

## Context

Found in BL-177. Measured, the last stderr line of `mlr -n put 'end{print 1 X 2}'`: for X a backslash, `mlr: lexer error: lexer: unrecognized input '\\'` (two backslashes; snip data writes one); for X the characters U+0001, U+001B and U+007F, `'\x01'`, `'\x1b'` and `'\x7f'` (snip data writes U+0001 raw; the other two are not measured in snip). A backquote is shown as it is in both. `DslParseException` puts the token text in the message unescaped, and DslParserTests pins the raw U+0001, which is wrong. Measure the control characters with a short escape in Go (such as U+0007 and U+0008) and the single quote before pinning them.

## Acceptance criteria

- [x] DslParserTests pins mlr's measured message for a backslash, U+0001, U+001B and U+007F.
- [x] `Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/LexerErrorDifferentialTests.cs` compares the command lines above with the pinned mlr 6.24.0 and passes, and the BL-469 line is gone from KnownDifferences.txt.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- `touches` widened: `GoStringQuoting` already quoted the token of a parse error, so the lexer error uses it too instead of a second copy; and a sentence of ADR-0282 was a correction asked for with this task (BL-700 names the ADR folder, but works on another subject).
- Measured with mlr 6.24.0 on Windows, `end{print 1 X 2}` for X every C0 character, DEL, U+0080 to U+009F and more: `\a`, `\b`, `\v` and `\f` by name, the other C0 characters and DEL as `\x01`, U+0080 to U+009F as `\u0080`, a single quote as `\'` and a backslash as `\\`; a double quote and a backquote stay as they are. Tab, line feed and carriage return are whitespace.
- Everything from U+00A0 up starts a name, so it reaches the parse error instead, quoted as a string: U+200B, U+FEFF, U+E000 and other characters Go does not print as `\u200b`, beyond the basic plane as `\U000e0001`. snip wrote these raw too; fixed here. An invalid byte is U+FFFD.
- Left: characters newer than Unicode 15 (BL-725) and the count of U+FFFD for bytes that are not UTF-8 (BL-640), each with a KnownDifferences.txt line.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0538da79 d2bd27c4 afa6a2f6.
- 2026-12-23: Doing -> Done. DSL parse and lexer errors quote control, unprintable and quote characters as mlr 6.24.0 does.
