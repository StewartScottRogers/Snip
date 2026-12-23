---
id: BL-555
title: Run snip view as bat runs when standard output is a terminal: automatic paging, colour and decorations
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-293]
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-555 — Run snip view as bat runs when standard output is a terminal: automatic paging, colour and decorations

## Goal

snip view writing to a terminal pages (less -R -F -K), colours and decorates as bat 0.27.0 does there with no option given.

## Context

snip view behaves as bat with standard output not a terminal wherever it writes (ADR-0044, ADR-0134), so at a terminal --paging=auto starts no pager and nothing is coloured or decorated. The rules are in App::config, App::style_components and is_interactive_output (src/bin/bat/app.rs, MIT): paging, colour (unless NO_COLOR), decorations, wrapping, the terminal's width and loop_through all depend on it. BatPaging.ForInputs, BatSettings and IPagerProcesses.IsTerminal (ADR-0198) are where to start.

## Acceptance criteria

- [ ] With a fake terminal, unit tests pin the paging mode, colour, style components and wrapping bat 0.27.0 chooses for a file, for standard input, with -pp and with NO_COLOR.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 35abcab8 e2545c4f.
