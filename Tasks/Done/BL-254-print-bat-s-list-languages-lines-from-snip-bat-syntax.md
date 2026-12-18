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
completed: 2026-12-18
---
# BL-254 — Print bat's --list-languages lines from Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax prints bat 0.27.0's --list-languages lines for the embedded syntaxes.

## Context

Translate list_languages / get_languages (src/assets.rs, src/bin/bat/main.rs): piped, bat prints 188 'Name:ext,ext,...' lines, including globs from its builtin mappings. Syntaxes Snip may not embed (Bat.md Embed no) are missing; that difference is the differential task's KnownDifferences.txt line. bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md): its own Rust source at tag v0.27.0 may be read and translated, its bundled syntaxes only as ADR-0044 and Bat.md's "Syntaxes" table record. The pinned bat 0.27.0 binary decides the right answer (ADR-0002). BCL only.

## Acceptance criteria

- [x] --list-languages prints bat 0.27.0's lines for the embedded syntaxes, in bat's order and format, pinned by a unit test against the measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

Split from BL-138.
Continues the stashed work of BL-138.
Take LanguageList, the Mapping files and their tests from the stash (28051cdebd5600cf704ba62d8f2dce7625929f3c^3). The Mapping files are the builtin mappings the list needs; BL-139 builds selection on them.
2026-12-18 run: LanguageList, the three Mapping files and their tests came from the stash unchanged except two coverage fixes (an unreachable null branch in LanguageList; a `a/**b` glob case for SyntaxMappingRule). Re-measured bat 0.27.0 `--list-languages` (HOME and XDG_CONFIG_HOME unset, stdout to a file): 188 lines, byte-identical to MeasuredBatLanguageList. BL-253's open question resolved: ACUCOBOL, OpenCOBOL, Unit Test Report and R Console are not hidden; they declare `file_extensions: []`, an empty list, so bat's own filter (main.rs get_languages: not hidden and file_extensions not empty) drops them, as it drops the other seven Snip syntaxes with no extensions; pinned by Format_EmbeddedSyntaxesWithAnEmptyExtensionList_AreLeftOutAsBatLeavesThemOut. Snip prints 172 of bat's 188 lines (the 16 missing are the unembeddable syntaxes) and SystemVerilog keeps `v`, which bat gives Verilog: both are for the differential task's KnownDifferences line. Snip.Bat.Syntax.UnitLibrary: 100% line, 100% branch, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 121393a8 4deda7fa.
- 2026-12-18: Doing -> Done. LanguageList prints bat 0.27.0's --list-languages lines for the embedded syntaxes, pinned against the measured output; Snip.Bat.Syntax at 100% line and branch
