---
id: BL-254
title: Print bat's --list-languages lines from Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136, BL-137, BL-253]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue/LanguageList.cs, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Catalogue/LanguageListTests.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Catalogue/MeasuredBatLanguageList.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Mapping]
requirement: none
created: 2026-12-17
completed:
---
# BL-254 — Print bat's --list-languages lines from Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax prints bat 0.27.0's --list-languages lines for the embedded syntaxes.

## Context

Translate list_languages / get_languages (src/assets.rs, src/bin/bat/main.rs): piped, bat prints 188 'Name:ext,ext,...' lines, including globs from its builtin mappings. Syntaxes Snip may not embed (Bat.md Embed no) are missing; that difference is the differential task's KnownDifferences.txt line. bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md): its own Rust source at tag v0.27.0 may be read and translated, its bundled syntaxes only as ADR-0044 and Bat.md's "Syntaxes" table record. The pinned bat 0.27.0 binary decides the right answer (ADR-0002). BCL only.

## Acceptance criteria

- [ ] --list-languages prints bat 0.27.0's lines for the embedded syntaxes, in bat's order and format, pinned by a unit test against the measured output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

Split from BL-138.
Continues the stashed work of BL-138.
Take LanguageList, the Mapping files and their tests from the stash (28051cdebd5600cf704ba62d8f2dce7625929f3c^3). The Mapping files are the builtin mappings the list needs; BL-139 builds selection on them.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 121393a8 4deda7fa.
