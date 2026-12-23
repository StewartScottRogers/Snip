---
id: BL-298
title: Port snip view's decorated --list-languages table
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue/LanguageList.cs, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue/ListedLanguage.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0134-bat-command-wiring-without-colour-and-the-features-it-does-not-port-yet.md]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-298 — Port snip view's decorated --list-languages table

## Goal

snip view -L with decorations on (-n, --decorations=always) prints bat 0.27.0's table: names padded to the longest, extensions wrapped to the terminal width.

## Context

BL-111 prints the piped Name:ext list (LanguageList.Format) and answers the decorated form with "not yet ported" (BatRun.ListLanguages). Translate get_languages' non-loop-through branch from src/bin/bat/main.rs at a1a7917 and measure with the pinned bat.exe at --terminal-width 40 and 80.

## Acceptance criteria

- [x] snip view -L --decorations=always --terminal-width=80 prints bat 0.27.0's lines for every syntax Snip embeds, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- Touches widened: the table needs the listed syntaxes as data, not text (`LanguageList.FindLanguages`), the differential
  test holds its cases, and ADR-0134 called the option not ported. No other task in Doing names these files.
- The longest name, "Bourne Again Shell (bash)", is one Snip bundles, so the padding is bat's own 25 columns.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 238f210b e2545c4f.
- 2026-12-23: Doing -> Done. snip view -L with decorations or colour on prints bat's table, wrapped to the terminal width
