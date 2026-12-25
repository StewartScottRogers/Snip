---
id: BL-943
title: Write U+FFFD for control characters in file names when snip search writes to a terminal, as rg does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Standard, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Colours/HyperlinkPath.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Colours/HyperlinkPathTests.cs, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Flags, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Documentation/Product/Upstreams/Ripgrep.md, Documentation/Planning/Decisions/ADR-0452-at-a-terminal-snip-search-writes-u-fffd-for-control-characters-in-names-as-ripgrep-does.md, Documentation/Planning/Decisions/ADR-0415-at-a-terminal-snip-shows-control-characters-in-names-and-field-values-as-text-and-leaves-lines-and-programs-output-alone.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-943 — Write U+FFFD for control characters in file names when snip search writes to a terminal, as rg does

## Goal

At a terminal, a file name cannot send `snip search`'s user an escape sequence or forge a line: `snip search` writes U+FFFD where rg 16.0.0 does. To a pipe or a file every byte stays rg's.

## Context

ADR-0415 assumed that rg sends names raw. Measured in this task, it does not: at a terminal it writes U+FFFD for each control character of a path. ADR-0452 therefore corrects ADR-0415 for `snip search` only.

That goes for headings, the path before a line, `-l`, `--files`, `-c`, the notice about a binary file, and, when standard error itself is a terminal, the paths in messages. The address of a hyperlink stays percent-encoded.

Unchanged: the lines found, which are content; `--json`; and format and bidirectional characters.

## Acceptance criteria

- [x] Notes and ADR-0452 say what rg writes at a pseudo-terminal: for all of C0, DEL, C1, a byte that is not UTF-8 and format characters, and which stream decides.
- [x] With a fake terminal, unit tests pin a name with ESC, a line feed, a tab, DEL and U+009B in a heading, before a line, and under `-l`, `-c` and `--files`.
- [x] Unit tests pin that a matched line with ESC is unchanged at a terminal, and that names keep every byte when the output is not a terminal, through the .NET API and the MCP server's writers too.
- [x] A unit test pins a message about such a path, with standard error a terminal and not one: at a terminal every path in it is replaced, also the second one, which rg sends raw.
- [x] A differential test at a pseudo-terminal on Linux finds standard output byte for byte as rg's, and one on Windows does for the characters a name may hold there.
- [x] A search that prints a million lines to a pipe takes no more processor time than before, measured with the builds in turn.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

- The coordinator chose U+FFFD over ADR-0415's `\x1B` from this task's measurement, and had the goal and criteria changed to match.
- rg 16.0.0 on Linux at a pseudo-terminal: one U+FFFD for each of U+0001 to U+001F (tab included), U+007F, U+0080 to U+009F, and a lone byte 80 to 9F. Raw: U+00A0, U+202E, U+200E, U+2066, U+200D, U+FEFF, U+2028, U+2029, U+00AD, private use, the bytes A0 and FF, and a character cut short (E2 82). `--path-separator` is applied first, so a control given there is replaced too.
- Each stream decides for itself: with only standard output a terminal, messages are raw; with only standard error one, they are replaced. `--color=always` into a pipe stays raw. In messages rg replaces only a path that leads it (`PATH: ...`), not the second path of `IO error for operation on PATH`, nor paths of `-f`, arguments, logs and `--pre`'s standard error.
- A hyperlink's address also sent C1 controls raw, where rg percent-encodes them and each byte that is not UTF-8, to a pipe too: fixed here (`HyperlinkPath`).
- Checked: the differential tests at a Linux pseudo-terminal (80 with the colour ones) and in a Windows pseudo-console (5) match rg. Processor time, old and new build in turn, 12 runs each: a million lines to a pipe, median 2.42 s before and 2.35 s after; `-l` over 5,000 files, 1.74 s and 1.45 s. The computer was busy, so this shows only that it is not slower.
- `touches` was widened after checking that no other task in Doing names these files: messages are written through one new class, which has to know a line feed in a path from rg's own.

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 6f3140a7 f99a9737 ebe9ee8a 4c89040b 45a3a303 4ee1942c.
- 2026-12-25: Doing -> Backlog. Goal and criteria follow the measured rg, as the coordinator decided; claimed again at once.
- 2026-12-25: Backlog -> Doing. Criteria at claim: d9d3d1dd 02827fee bc1e692e 0eadcd23 6b6fda3c c0d677c4 45a3a303 4ee1942c.
- 2026-12-25: Doing -> Done. At a terminal, snip search writes U+FFFD for control characters in names as rg does, and in messages for every path.
