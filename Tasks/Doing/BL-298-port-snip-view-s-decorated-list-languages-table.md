---
id: BL-298
title: Port snip view's decorated --list-languages table
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-298 — Port snip view's decorated --list-languages table

## Goal

snip view -L with decorations on (-n, --decorations=always) prints bat 0.27.0's table: names padded to the longest, extensions wrapped to the terminal width.

## Context

BL-111 prints the piped Name:ext list (LanguageList.Format) and answers the decorated form with "not yet ported" (BatRun.ListLanguages). Translate get_languages' non-loop-through branch from src/bin/bat/main.rs at a1a7917 and measure with the pinned bat.exe at --terminal-width 40 and 80.

## Acceptance criteria

- [ ] snip view -L --decorations=always --terminal-width=80 prints bat 0.27.0's lines for every syntax Snip embeds, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 238f210b e2545c4f.
