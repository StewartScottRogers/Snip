---
id: BL-295
title: Port snip view's terminal colour-scheme detection for --theme=auto
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection, Original/Bat/Snip.Bat.Themes.UnitTests/Selection]
requirement: none
created: 2026-12-18
completed:
---
# BL-295 — Port snip view's terminal colour-scheme detection for --theme=auto

## Goal

snip view --theme=auto:always (and auto with a terminal) asks the terminal for its background colour as bat 0.27.0 does (OSC 11 through the terminal-colorsaurus crate) and picks --theme-dark or --theme-light from the answer.

## Context

ThemeSelector (Snip.Bat.Themes) gives the default dark theme because no colour scheme is detected with standard output not a terminal (ADR-0044); auto:always still asks the terminal in bat. Translate bat's theme.rs color_scheme at a1a7917; the terminal query is real I/O, so put it behind a seam with a fake in unit tests. Measure with the pinned bat.exe in a terminal that answers OSC 11 and one that does not.

## Acceptance criteria

- [ ] With a fake terminal answering a light background, snip view --theme=auto:always --list-themes marks bat's light default theme as bat 0.27.0 does, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f62b6f93 e2545c4f.
