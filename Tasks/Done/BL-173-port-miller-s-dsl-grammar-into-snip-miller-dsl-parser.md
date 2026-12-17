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
completed: 2026-12-17
---
# BL-173 — Port Miller's DSL grammar into Snip.Miller.Dsl.Parser

## Goal

Snip.Miller.Dsl.Parser turns a Miller 6.24.0 DSL program into a syntax tree, and rejects bad programs with Miller's messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Miller generates its parser from pkg/parsing/mlr.bnf (GOCC); translate the grammar into a hand-written recursive-descent parser with the same precedence and associativity, not a generated one. Cover every keyword mlr help list-keywords lists (Miller.md, DSL), field names ($a, ${a b}, $*, positional $[[1]] and $[[[1]]]), out-of-stream variables (@x, @*), typed locals, literals (int forms, float, string escapes, case-insensitive regex "..."i), maps and arrays with slices, every operator mlr help list-operators lists, begin and end blocks, func and subr, emit/emitp/emitf with redirects, tee/print/dump redirects, comments. Errors: mlr: cannot parse DSL expression. then mlr: parse error: unexpected EOF ("") or unexpected <token> ("text"), as Miller.md's Errors table shows; measure each message. No reference to other Miller parts: the tree is this library's own.

## Acceptance criteria

- [x] Every keyword and operator the Context names parses into the syntax tree, with Miller's precedence pinned by unit tests (ambiguous cases measured with mlr -n put 'end{print ...}').
- [x] Parse errors give mlr 6.24.0's two-line message with the measured token text, each case pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Parser.UnitLibrary passes every gate.

## Notes

- Read pkg/parsing/mlr.bnf at v6.24.0 (BSD-2-Clause, per Miller.md) and translated it into a hand-written recursive-descent parser (ADR-0083): `DslParser.Parse` returns a `DslNode` tree that mirrors Miller's AST node for node, and `DslSyntaxTreePrinter.Print` prints it as `mlr put -v` does. That made it possible to measure the expected trees straight from mlr.
- Measured with mlr 6.24.0: 138 programs' `put -v` trees are in Fixtures/TreeCases.txt. They cover every keyword, operator, literal form, field and oosvar form, slice, emit/tee/print/dump redirect, typed local, func/subr and the four for-loop forms. The ambiguous precedence cases are among them: `-$x ** 3` is `-($x ** 3)`, `2 ** -3 ** 2` is `2 ** (-(3 ** 2))`, `!a ?? b` is `!(a ?? b)`, `a . b * c` is `(a . b) * c`, `a ?? b ??? c ?? d`, and nested ternaries. 110 bad programs' error lines are in Fixtures/ErrorCases.txt. Both fixtures are embedded resources, so the tests do not read the disk.
- Measured quirks the parser follows: the lexer is lazy, so a parse error before unreadable input wins. A lexer error names the first character of the failed token (`"\q"` gives `'"'`). The error token text is quoted Go `%q` style. `Inf` and `NaN` lex but do not parse. `elif` may follow `else`. `func(a){}(1)` is an error. `emit (@a, @b)` adopts the lashed arguments as children.
- Not parse errors, so left out: Miller's post-parse checks (return outside func, `M_PI = 3`, non-final triple-for continuations). Filed as BL-179.
- Choice with a default: `GoStringQuoting` escapes control characters as `\xNN`. Tokens can never hold them: strings and braced names refuse control characters. Go would also escape non-printable non-ASCII characters (such as U+00AD) as `\u`; this quotes them as written.
- Gates: build clean, fast tests green (Snip.Miller.Dsl.Parser.UnitTests 302 passed), Measure-CodeQuality -Library Snip.Miller.Dsl.Parser.UnitLibrary: 0 failing members. Tests are platform-neutral: no paths, files or processes.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b7328aa6 0d098b4d 3952012a.
- 2026-12-17: Doing -> Done. DslParser parses every Miller 6.24.0 DSL form into Miller's AST shape, with mlr's measured parse and lexer error messages
