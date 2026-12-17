---
id: BL-213
title: Port jq's parser into Snip.Jq.Parser
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-212]
touches: [Original/Jq/Snip.Jq.Parser.UnitLibrary, Original/Jq/Snip.Jq.Parser.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-213 — Port jq's parser into Snip.Jq.Parser

## Goal

Snip.Jq.Parser parses a jq program into a syntax tree with jq-1.8.2's precedence and reports syntax errors with jq's exact message, program line and caret.

## Context

Filed by BL-026. Grammar from src/parser.y: pipes, comma, alternative //, assignments, reduce, foreach, if/elif/else, try/catch, label/break, def with filter and $ parameters, ?// destructuring, optional ?, slices, object construction shorthand, import/include directives. Error form measured: `jq: error: syntax error, unexpected end of file at <top-level>, line 1, column 2:`, the program line indented four spaces, a caret line. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Each construct above parses into its tree node, pinned by unit tests.
- [x] The `.+` syntax error renders exactly as Jq.md measures, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Parser.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: d8d83374 446f4c12 5ce55b89.
- 2026-12-17: Doing -> Done. Snip.Jq.Parser parses jq programs with jq-1.8.2's own bison tables into a syntax tree and reports jq's exact syntax errors
