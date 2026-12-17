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
completed: 2026-12-17
---
# BL-116 — Port bat's style components, header, grid, numbers, snip and wrapping into Snip.Bat.Decorations

## Goal

Snip.Bat.Decorations draws bat 0.27.0's decorations without colour: --style components (default, auto, full, plain, header, header-filename, header-filesize, grid, rule, numbers, snip), -n, -b, --wrap, -S and --terminal-width.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/style.rs, src/decorations.rs and the panel and header code of src/printer.rs. Bat.md's Decorations table pins the bytes: the grid uses U+2500 with U+252C, U+253C, U+2534 at the number column, headers File: <name> and <BINARY>, a blank line between files, the snip line between ranges. Width comes from --terminal-width (no terminal: measured 79 here; take the console width through a seam). Git change markers are a separate task (the Changes subfolder); leave the changes component a no-op slot it fills. Code in the Style subfolder, tests in Style.

## Acceptance criteria

- [x] Each row of Bat.md's Decorations table is reproduced byte for byte by a unit test.
- [x] --wrap character/word/never and -S at a given --terminal-width break or chop lines as bat 0.27.0 does, pinned by unit tests on measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Decorations.UnitLibrary passes every gate.

## Notes

- Measured with the pinned bat 0.27.0 (`--decorations=always --color=never --terminal-width=N`) on 2026-12-17; every expected string in Style tests is measured or follows from a measured rule. Decisions in ADR-0046.
- `--wrap=word` exists in 0.27.0 (measured): breaks at the last whitespace that fits and drops the whitespace at the break; a longer word breaks by character. `-S` wins over `--wrap` in either order and writes the line whole (no truncation when not paging).
- Tabs are expanded by the caller (BL-115) before `StylePrinter.WriteLine`; equivalent because bat expands from the line start. The changes column is the `ILineChangeMarkers` slot BL-117 fills; without markers it is left out, as bat leaves it out for a file outside Git.
- `-b`: `NonblankLineNumbers` counts every line read, printed or not (measured `-b -r 2:5`). Oddity left for BL-111/BL-114: bat 0.27.0 printed nothing for `-b -r 5 s.txt`.
- Bat.md (BL-105 holds it) could gain the wrapping measurements; left for that file's owner. --ai-help unchanged: `snip view` is not wired yet (BL-111).
- The criterion about CI on Linux and macOS is met by platform-neutral tests (no paths, OS or file system); fast tests green on Windows.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 4634e26f c65f057d e33dada7.
- 2026-12-17: Doing -> Done. Style components, header, grid, numbers, snip, -b and character/word/never wrapping drawn byte for byte as bat 0.27.0; 126 unit tests, quality gate green
