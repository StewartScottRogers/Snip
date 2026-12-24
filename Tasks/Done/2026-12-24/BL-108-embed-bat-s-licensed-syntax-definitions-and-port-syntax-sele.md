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
completed: 2026-12-24
---
# BL-108 — Embed bat's licensed syntax definitions and port syntax selection and --list-languages into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax embeds every syntax definition Bat.md marks Embed yes, with patches applied, picks a syntax as bat 0.27.0 does (-l by name or extension, file name, first line, --map-syntax, --ignored-suffix, --fallback-syntax) and prints --list-languages.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/assets.rs, src/syntax_mapping.rs and src/syntax_mapping/builtins. Embed the definitions as resources (no reflection beyond GetManifestResourceStream, AOT-safe) and keep their notices in an acknowledgements resource. bat --list-languages prints 188 lines piped; an unknown -l is [bat error]: unknown syntax: 'x', exit 1. Assets Bat.md marks no are one line each in KnownDifferences.txt, filed by the differential task.

## Acceptance criteria

- [x] The work was done elsewhere: BL-136, BL-137 and BL-139, and BL-253 to BL-255 for BL-138, all in `Done`.

## Notes

- 2026-12-17 (lane 4): Split before any code, as too big for one run: embedding 117 licensed syntax rows (sublimehq/Packages plus 02_Extra submodules and in-tree files, each fetched at its pinned commit with bat's patches), making every one load, the language list and the selection logic are four runs of work. BL-136 imports 01_Packages (with the import script and the csproj glob), BL-137 imports 02_Extra, BL-138 loads every definition and prints --list-languages, BL-139 ports syntax selection (the last part, depending on the others). BL-111's depends-on now names BL-136..BL-139 instead of BL-108. No differential cases are added, so no harness work was needed.

Closed by BL-928 as already done elsewhere: BL-136, BL-137 and BL-139, and BL-253 to BL-255 for BL-138.

The criteria before that, none of them ticked:

- Every definition Bat.md marks Embed yes loads, and --list-languages prints bat 0.27.0's lines for those syntaxes, pinned by a unit test.
- Syntax selection by -l name and extension, file name, first line, --map-syntax, --ignored-suffix and --fallback-syntax matches bat 0.27.0 on measured cases, and an unknown -l gives its message, pinned by unit tests.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 58ee14d7 b057ff82 4deda7fa.
- 2026-12-17: Doing -> Deferred. Split into BL-136, BL-137, BL-138, BL-139
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0a173e47.
- 2026-12-24: Doing -> Done. No open work: done by BL-136, BL-137 and BL-139, and BL-253 to BL-255 for BL-138 (ADR-0395, BL-928).
