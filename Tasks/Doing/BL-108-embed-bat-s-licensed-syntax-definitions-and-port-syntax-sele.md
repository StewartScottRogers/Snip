---
id: BL-108
title: Embed bat's licensed syntax definitions and port syntax selection and --list-languages into Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Snip.Bat.Syntax.UnitLibrary.csproj, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection]
requirement: none
created: 2026-12-17
completed:
---
# BL-108 — Embed bat's licensed syntax definitions and port syntax selection and --list-languages into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax embeds every syntax definition Bat.md marks Embed yes, with patches applied, picks a syntax as bat 0.27.0 does (-l by name or extension, file name, first line, --map-syntax, --ignored-suffix, --fallback-syntax) and prints --list-languages.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/assets.rs, src/syntax_mapping.rs and src/syntax_mapping/builtins. Embed the definitions as resources (no reflection beyond GetManifestResourceStream, AOT-safe) and keep their notices in an acknowledgements resource. bat --list-languages prints 188 lines piped; an unknown -l is [bat error]: unknown syntax: 'x', exit 1. Assets Bat.md marks no are one line each in KnownDifferences.txt, filed by the differential task.

## Acceptance criteria

- [ ] Every definition Bat.md marks Embed yes loads, and --list-languages prints bat 0.27.0's lines for those syntaxes, pinned by a unit test.
- [ ] Syntax selection by -l name and extension, file name, first line, --map-syntax, --ignored-suffix and --fallback-syntax matches bat 0.27.0 on measured cases, and an unknown -l gives its message, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 58ee14d7 b057ff82 4deda7fa.
