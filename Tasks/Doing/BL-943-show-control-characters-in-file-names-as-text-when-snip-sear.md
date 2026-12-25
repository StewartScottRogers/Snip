---
id: BL-943
title: Show control characters in file names as text when snip search writes to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Standard, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepRun.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepCommand.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepEnvironment.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepMessages.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching, Original/Ripgrep/Snip.Ripgrep.UnitTests, Documentation/Product/Upstreams/Ripgrep.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed:
---
# BL-943 — Show control characters in file names as text when snip search writes to a terminal

## Goal

At a terminal, a file name cannot send `snip search`'s user an escape sequence or forge a line. To a pipe or a file every byte stays rg's.

## Context

Decided in ADR-0415; found while deciding it (BL-732) by reading the code, which holds no replacement: `PrintedPath` gives the path's bytes as they are. Before building, measure on Linux what the pinned rg writes at a pseudo-terminal for a name with ESC, a line feed and U+009B.

At a terminal, each control character of a name but a tab (C0, DEL, C1) is to be written as `snip find` writes it: `\x1B`, `\x0A`, `\x9B`. That goes for headings, the path before a line, `-l`, `--files`, `-c`, the notice about a binary file, and, when standard error itself is a terminal, the paths in messages. The address of a hyperlink stays percent-encoded.

Unchanged: the lines found, which are content and stay as `cat` would show them; `--json`; and format and bidirectional characters.

## Acceptance criteria

- [ ] Notes say what rg writes at a pseudo-terminal for the three names.
- [ ] With a fake terminal, unit tests pin a name with ESC, a line feed, DEL and U+009B in a heading, before a line, and under `-l`, `-c` and `--files`.
- [ ] Unit tests pin that a matched line with ESC is unchanged at a terminal, and that names keep every byte when the output is not a terminal.
- [ ] A unit test pins a message about such a path, with standard error a terminal and not one.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [ ] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 6f3140a7 f99a9737 ebe9ee8a 4c89040b 45a3a303 4ee1942c.
