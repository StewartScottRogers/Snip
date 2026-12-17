---
id: BL-212
title: Port jq's lexer into Snip.Jq.Lexer
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Lexer.UnitLibrary, Original/Jq/Snip.Jq.Lexer.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-212 — Port jq's lexer into Snip.Jq.Lexer

## Goal

Snip.Jq.Lexer turns a jq program into tokens with line and column positions, as jq-1.8.2's src/lexer.l does.

## Context

Filed by BL-026. Tokens: keywords, identifiers, $names and $__loc__, field names (.foo, ."foo"), numbers, string literals with \(...) interpolation and @format prefixes, operators (|= += //= ?// etc.), comments. Positions feed the parser's `at <top-level>, line L, column C` messages. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Every token kind above has a unit test, including nested string interpolation.
- [x] An unterminated string and an invalid character each give a positioned lexical error, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Lexer.UnitLibrary passes every gate.

## Notes

- Translated from jq-1.8.2 src/lexer.l (MIT; fetched at the tag) and measured with the pinned jq.exe: error messages and columns for INVALID_CHARACTER, unterminated strings and interpolations, every jv_parse escape error (line/column of the wrapped run), byte-based columns, comment backslash continuation.
- Choice: the lexer returns jq's INVALID_CHARACTER tokens and an EndOfFile token carrying the previous token's span, plus the first lexical error with the start of jq's message; the "expecting ..." tail and the bison token names are left to the parser, which knows them. No ADR: it follows lexer.l directly.
- Measure-CodeQuality -Library Snip.Jq.Lexer.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. 144 lexer tests; dotnet build clean, fast tests green. Platform-neutral: tests use in-memory strings only.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 929a6ba3 36f72ccd 6a74c635.
- 2026-12-17: Doing -> Done. Snip.Jq.Lexer tokenises jq programs as jq-1.8.2's lexer.l, with byte positions and positioned lexical errors
