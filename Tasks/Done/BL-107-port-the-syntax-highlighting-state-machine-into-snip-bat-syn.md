---
id: BL-107
title: Port the syntax highlighting state machine into Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-106]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Highlighting, Original/Bat/Snip.Bat.Syntax.UnitTests/Highlighting]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-107 — Port the syntax highlighting state machine into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax turns lines of text into scope-stacked tokens as syntect does: the context stack, push, pop, set, embed with escape, captures, include, prototype and with_prototype, carried line to line.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate syntect's src/parsing/parser.rs (MIT). Output is a list of (text, scope stack operations) per line that the Themes part styles. Tests use definitions written for the tests. Code in Highlighting, tests in Highlighting.

## Acceptance criteria

- [x] Each context operation listed in the goal has a unit test whose scopes match what syntect's parser gives for the same definition and input (read from syntect's own tests or derived by hand from its source).
- [x] State carries across lines (a block comment opened on one line closes on a later one), pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

- Translated syntect 5.2's parser.rs (ParseState: parse_next_token, find_best_match, search, exec_pattern, push_meta_ops, perform_op) and its linking (__start/__main, embed as a push of an escape context plus an escape-lookahead with_prototype, recursively_mark_no_prototype) into Highlighting: LinkedSyntaxSet, SyntaxLineParser, MetaScopeChanges, ScopeStack, ScopedTextSplitter. Decisions are in ADR-0052.
- The expected scopes in SyntaxLineParserTests are derived by hand from syntect's source, because bat prints colours, not scopes, so the pinned binary cannot show them. Each operation has its own test: push/pop with meta scopes, set, embed with escape (and with with_prototype), captures, include, prototype (and the contexts it reaches), with_prototype, cross-syntax references, clear_scopes, back-references, pop: 2, and the guard against a non-consuming push and pop looping. ParseLine_BlockComment_StaysOpenAcrossLinesUntilItCloses pins state across lines.
- syntect 5.2 has no pop: N above 1; Snip pops N contexts (ADR-0052). Indices are UTF-16 code units, not bytes.
- Measured: Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary gives 100% line, 100% branch, 0 failing members and a worst CRAP score of 10. dotnet build is clean and the fast tests are green. The tests are platform-neutral (they use in-memory strings only), so CI on Linux and macOS is unaffected.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: dfb7ae9c 671e12e5 4deda7fa.
- 2026-12-17: Doing -> Done. Snip.Bat.Syntax parses lines into scope stack changes as syntect's parser does
