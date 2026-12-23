---
id: BL-295
title: Port snip view's terminal colour-scheme detection for --theme=auto
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection, Original/Bat/Snip.Bat.Themes.UnitTests/Selection, Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0217-snip-view-asks-the-terminal-for-its-colours-and-does-not-lose-what-is-typed.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-295 — Port snip view's terminal colour-scheme detection for --theme=auto

## Goal

snip view --theme=auto:always (and auto with a terminal) asks the terminal for its background colour as bat 0.27.0 does (OSC 11 through the terminal-colorsaurus crate) and picks --theme-dark or --theme-light from the answer.

## Context

ThemeSelector (Snip.Bat.Themes) gives the default dark theme because no colour scheme is detected with standard output not a terminal (ADR-0044); auto:always still asks the terminal in bat. Translate bat's theme.rs color_scheme at a1a7917; the terminal query is real I/O, so put it behind a seam with a fake in unit tests. Measure with the pinned bat.exe in a terminal that answers OSC 11 and one that does not.

## Acceptance criteria

- [x] With a fake terminal answering a light background, snip view --theme=auto:always --list-themes marks bat's light default theme as bat 0.27.0 does, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- Widened `touches` with documents only: the crates' licences and the measurements (Bat.md), ADR-0217 and its README row, and
  the shared terminal device's CLAUDE.md, which now names snip view as a user. BL-501 (Doing) names the Decisions folder; the
  only shared file there is the merge=union README.
- Design (ADR-0217): the question and answers are pure code in Snip.Bat.Themes.Selection; `TerminalColourSchemeDetector` asks
  over Snip.TerminalDevices behind `IBatTerminal`. Typed input is kept, where bat loses it.
- bat marks the default theme only when the list is decorated or coloured, or at a terminal; piped plain it prints the names
  alone, so the unit test of criterion 1 adds `--decorations=always` (Bat.md, "The terminal's colour scheme").
- Measured by hand with the pinned bat.exe and snip in a Windows pseudoconsole, and snip on a Linux pty in a container. macOS
  was not measured.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f62b6f93 e2545c4f.
- 2026-12-22: Doing -> Done. snip view asks the terminal for its colours under --theme=auto and picks the dark or light theme as bat 0.27.0 does, keeping what is typed meanwhile
