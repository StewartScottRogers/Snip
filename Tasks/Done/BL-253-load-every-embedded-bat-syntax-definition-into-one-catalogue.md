---
id: BL-253
title: Load every embedded bat syntax definition into one catalogue in Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136, BL-137, BL-255]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue/EmbeddedSyntaxResources.cs, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue/SyntaxCatalogue.cs, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Catalogue/EmbeddedSyntaxResourcesTests.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Catalogue/SyntaxCatalogueTests.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-253 — Load every embedded bat syntax definition into one catalogue in Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax loads every embedded syntax definition into one catalogue, in the order of bat's syntax set.

## Context

SyntaxDefinitionLoader.Load(text, fallbackName) reads one definition. Fix the loader (YAML subset, Oniguruma translation, variables) for whatever an embedded definition still needs, each fix with a focused unit test. bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md): its own Rust source at tag v0.27.0 may be read and translated, its bundled syntaxes only as ADR-0044 and Bat.md's "Syntaxes" table record. The pinned bat 0.27.0 binary decides the right answer (ADR-0002). BCL only.

## Acceptance criteria

- [x] Every embedded definition loads through SyntaxDefinitionLoader without an exception, pinned by a unit test over every resource.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

Split from BL-138.
Continues the stashed work of BL-138.
Take EmbeddedSyntaxResources, SyntaxCatalogue and their tests from the stash (in its untracked-files parent, 28051cdebd5600cf704ba62d8f2dce7625929f3c^3).
2026-12-18 run: the stash's loader fixes (multi-line scalars and flow collections, anchors and aliases,
`...` document end, hidden_file_extensions, non-mapping captures) had already landed in 6481ce7, so
only the four catalogue files came from the stash. All 206 embedded resources load; the catalogue is
Plain Text then the 206 in bat's sorted folder walk order (01_Packages before 02_Extra). Measured bat
0.27.0 `--list-languages` (188 entries): the 16 names it lists that Snip lacks (ARM Assembly, Fortran,
INI, Jinja2, Less, Racket, SSH Config, Todo.txt, Verilog and the like) are the syntaxes Bat.md's
"Syntaxes" table records as not embeddable for want of a licence; the 11 visible Snip syntaxes it does not list
(seven with no `file_extensions` key; ACUCOBOL, OpenCOBOL, Unit Test Report and R Console with one) are
for the language-list task to explain; this task only loads them. Snip.Bat.Syntax.UnitLibrary: 100% line, 100% branch,
worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9f08209a 4deda7fa.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9f08209a 4deda7fa.
- 2026-12-18: Doing -> Done. All 206 embedded bat syntaxes load into SyntaxCatalogue in bat's order; Snip.Bat.Syntax at 100% line and branch
