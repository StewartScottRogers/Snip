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
completed:
---
# BL-107 — Port the syntax highlighting state machine into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax turns lines of text into scope-stacked tokens as syntect does: the context stack, push, pop, set, embed with escape, captures, include, prototype and with_prototype, carried line to line.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate syntect's src/parsing/parser.rs (MIT). Output is a list of (text, scope stack operations) per line that the Themes part styles. Tests use definitions written for the tests. Code in Highlighting, tests in Highlighting.

## Acceptance criteria

- [ ] Each context operation listed in the goal has a unit test whose scopes match what syntect's parser gives for the same definition and input (read from syntect's own tests or derived by hand from its source).
- [ ] State carries across lines (a block comment opened on one line closes on a later one), pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: dfb7ae9c 671e12e5 4deda7fa.
