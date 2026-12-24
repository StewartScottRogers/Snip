---
id: BL-851
title: Refuse a string literal with a character past U+FFFF in snip data put, as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-851 — Refuse a string literal with a character past U+FFFF in snip data put, as mlr does

## Goal

`snip data put` refuses a string literal that holds a character past U+FFFF, such as an emoji, with mlr 6.24.0's lexer error.

## Context

Found in BL-789 on Windows. `mlr -n put 'end{print "<U+10000>"}'` (also from a file with `-f`) exits 1 with
`mlr: cannot parse DSL expression.` and `mlr: lexer error: lexer: unrecognized input '"'`. snip prints the character and exits 0. A string
with U+FFFD is accepted by both, and such a character in a comment is accepted by mlr. A field name with one got past mlr's lexer.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- Which characters mlr's lexer takes in a string was not measured further than these four.

Closed by BL-928 without building it, by the rule of ADR-0395: snip accepts what mlr refuses, and does what was meant. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- An Integration test compares a string literal with U+10000 and with U+1F600, a comment and a field name with one, with mlr: exit code, stdout and stderr.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every changed library.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): snip accepts what mlr refuses, and does what was meant.
