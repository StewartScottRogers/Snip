---
id: BL-173
title: Port Miller's DSL grammar into Snip.Miller.Dsl.Parser
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-173 — Port Miller's DSL grammar into Snip.Miller.Dsl.Parser

## Goal

Snip.Miller.Dsl.Parser turns a Miller 6.24.0 DSL program into a syntax tree, and rejects bad programs with Miller's messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Miller generates its parser from pkg/parsing/mlr.bnf (GOCC); translate the grammar into a hand-written recursive-descent parser with the same precedence and associativity, not a generated one. Cover every keyword mlr help list-keywords lists (Miller.md, DSL), field names ($a, ${a b}, $*, positional $[[1]] and $[[[1]]]), out-of-stream variables (@x, @*), typed locals, literals (int forms, float, string escapes, case-insensitive regex "..."i), maps and arrays with slices, every operator mlr help list-operators lists, begin and end blocks, func and subr, emit/emitp/emitf with redirects, tee/print/dump redirects, comments. Errors: mlr: cannot parse DSL expression. then mlr: parse error: unexpected EOF ("") or unexpected <token> ("text"), as Miller.md's Errors table shows; measure each message. No reference to other Miller parts: the tree is this library's own.

## Acceptance criteria

- [ ] Every keyword and operator the Context names parses into the syntax tree, with Miller's precedence pinned by unit tests (ambiguous cases measured with mlr -n put 'end{print ...}').
- [ ] Parse errors give mlr 6.24.0's two-line message with the measured token text, each case pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Parser.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b7328aa6 0d098b4d 3952012a.
