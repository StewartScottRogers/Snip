---
id: BL-294
title: Port snip view's --set-terminal-title
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection/TerminalTextSanitizer.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatPagerDifferentialTests.cs, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-294 — Port snip view's --set-terminal-title

## Goal

snip view --set-terminal-title writes bat 0.27.0's OSC 0 title sequence (bat: and the input titles, sanitized) whenever paging is not never, as bat's run_controller does.

## Context

BL-111 wires bat with standard output not a terminal, where paging is never and bat writes no title; the option is accepted and does nothing. Once the pager task lands, paging can be on: translate set_terminal_title_to and get_new_terminal_title from src/bin/bat/main.rs at a1a7917 and measure the bytes with the pinned bat.exe and --paging=always.

## Acceptance criteria

- [x] snip view --paging=always --set-terminal-title a.txt b.txt writes bat 0.27.0's title bytes before the content, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- `touches` widened: `TerminalTextSanitizer` (already bat's `sanitize_for_terminal`) is made public rather than copied, the differential tests gain title cases, and Bat.md no longer calls the option later work. No task in Doing named these files.
- Measured with the pinned bat.exe: the title goes to standard output before the pager starts, also when no file exists, the pager is refused or `--pager=` is empty; `-L` is titled `READER`; `--list-themes`, `-h` and the path options write none.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a6a468eb e2545c4f.
- 2026-12-22: Doing -> Done. snip view --set-terminal-title writes bat's OSC 0 title before the content whenever paging is on
