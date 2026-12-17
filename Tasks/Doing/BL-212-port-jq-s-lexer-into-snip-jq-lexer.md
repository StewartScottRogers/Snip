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
completed:
---
# BL-212 — Port jq's lexer into Snip.Jq.Lexer

## Goal

Snip.Jq.Lexer turns a jq program into tokens with line and column positions, as jq-1.8.2's src/lexer.l does.

## Context

Filed by BL-026. Tokens: keywords, identifiers, $names and $__loc__, field names (.foo, ."foo"), numbers, string literals with \(...) interpolation and @format prefixes, operators (|= += //= ?// etc.), comments. Positions feed the parser's `at <top-level>, line L, column C` messages. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Every token kind above has a unit test, including nested string interpolation.
- [ ] An unterminated string and an invalid character each give a positioned lexical error, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Lexer.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 929a6ba3 36f72ccd 6a74c635.
