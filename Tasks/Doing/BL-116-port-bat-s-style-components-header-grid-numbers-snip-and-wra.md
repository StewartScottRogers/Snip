---
id: BL-116
title: Port bat's style components, header, grid, numbers, snip and wrapping into Snip.Bat.Decorations
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Decorations.UnitLibrary/Style, Original/Bat/Snip.Bat.Decorations.UnitTests/Style]
requirement: none
created: 2026-12-17
completed:
---
# BL-116 — Port bat's style components, header, grid, numbers, snip and wrapping into Snip.Bat.Decorations

## Goal

Snip.Bat.Decorations draws bat 0.27.0's decorations without colour: --style components (default, auto, full, plain, header, header-filename, header-filesize, grid, rule, numbers, snip), -n, -b, --wrap, -S and --terminal-width.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/style.rs, src/decorations.rs and the panel and header code of src/printer.rs. Bat.md's Decorations table pins the bytes: the grid uses U+2500 with U+252C, U+253C, U+2534 at the number column, headers File: <name> and <BINARY>, a blank line between files, the snip line between ranges. Width comes from --terminal-width (no terminal: measured 79 here; take the console width through a seam). Git change markers are a separate task (the Changes subfolder); leave the changes component a no-op slot it fills. Code in the Style subfolder, tests in Style.

## Acceptance criteria

- [ ] Each row of Bat.md's Decorations table is reproduced byte for byte by a unit test.
- [ ] --wrap character/word/never and -S at a given --terminal-width break or chop lines as bat 0.27.0 does, pinned by unit tests on measured output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Decorations.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 4634e26f c65f057d e33dada7.
