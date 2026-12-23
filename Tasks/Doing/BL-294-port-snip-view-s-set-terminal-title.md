---
id: BL-294
title: Port snip view's --set-terminal-title
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-294 — Port snip view's --set-terminal-title

## Goal

snip view --set-terminal-title writes bat 0.27.0's OSC 0 title sequence (bat: and the input titles, sanitized) whenever paging is not never, as bat's run_controller does.

## Context

BL-111 wires bat with standard output not a terminal, where paging is never and bat writes no title; the option is accepted and does nothing. Once the pager task lands, paging can be on: translate set_terminal_title_to and get_new_terminal_title from src/bin/bat/main.rs at a1a7917 and measure the bytes with the pinned bat.exe and --paging=always.

## Acceptance criteria

- [ ] snip view --paging=always --set-terminal-title a.txt b.txt writes bat 0.27.0's title bytes before the content, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a6a468eb e2545c4f.
