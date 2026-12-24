---
id: BL-138
title: Load every embedded bat syntax definition and print bat's --list-languages from Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136, BL-137]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Catalogue, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-138 — Load every embedded bat syntax definition and print bat's --list-languages from Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax loads every embedded syntax definition into one catalogue and prints bat 0.27.0's --list-languages lines for them.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 (commit a1a7917e6bdceb8ba0563254b339935df914c9db) may be read and translated, but its bundled syntaxes only after each one's licence is recorded (ADR-0044); Bat.md's "Syntaxes" table records each, with the source repository and the commit v0.27.0 pins. The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning (Get-UpstreamBinaries.ps1). BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). The definitions are read by the existing Definitions/SyntaxDefinitionLoader (SyntaxDefinitionLoader.Load(text, fallbackName) returns a SyntaxDefinition with Name, Scope, FileExtensions, FirstLineMatch, Hidden). Split from BL-108.
Translate the listing in bat's src/assets.rs and src/bin/bat/app.rs / main.rs (list_languages): piped, bat --list-languages prints 188 lines, one per visible syntax, 'Name:ext,ext,...' (measure the exact format and order, and which entries bat adds from its builtin mappings). Fix the Definitions loader (YAML subset, Oniguruma translation, variables) for whatever an embedded definition needs, each fix with a focused unit test. Syntaxes bat ships that Snip may not embed (Bat.md Embed no) are missing from Snip's list; that difference is the differential task's KnownDifferences.txt line.

## Acceptance criteria

- [x] The work was done elsewhere: BL-253 to BL-255, all in `Done`.

## Notes

Closed by BL-928 as already done elsewhere: BL-253 to BL-255.

The criteria before that, none of them ticked:

- Every embedded definition loads through SyntaxDefinitionLoader without an exception, pinned by a unit test over every resource.
- --list-languages prints bat 0.27.0's lines for the embedded syntaxes, in bat's order and format, pinned by a unit test against the measured output.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9f08209a 121393a8 4deda7fa.
- 2026-12-17: Doing -> Deferred. Too big for one run; split into BL-255, BL-253 and BL-254.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: abbf5474.
- 2026-12-24: Doing -> Done. No open work: done by BL-253 to BL-255 (ADR-0395, BL-928).
