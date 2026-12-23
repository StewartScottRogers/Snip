---
id: BL-709
title: Show control characters as text when snip data writes records to a terminal
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-426]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Box/BoxRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvLiteRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvp/DkvpRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitLibrary/Markdown/MarkdownRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Pprint/PprintRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Tsv/TsvRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Xtab/XtabRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerTerminalOutputTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-709 — Show control characters as text when snip data writes records to a terminal

## Goal

Field names and values that `snip data` writes to a terminal cannot drive that terminal, as in mlr 6.24.0.

## Context

Found in BL-426. A security gap: a CSV file from someone else can set the window title, write the clipboard (OSC 52) or clear the screen when `snip data` shows it. mlr replaces the control characters by default; `--pass-terminal-escapes` turns that off. snip accepts that flag and nothing reads it (`MillerOptions.PassTerminalEscapes`).

Measured with mlr 6.24.0 on Windows, in a pseudo-terminal, on a DKVP record `a=x<ESC>]0;owned<BEL>y,b<0x01>c=<DEL>3`:

- `mlr cat esc` shows `x^[]0;owned^Gy`, the key `b^Ac` and the value `^?3`, all as plain text.
- `mlr --pass-terminal-escapes cat esc` sends the bytes, and the window title becomes `owned`.
- `mlr --ojson cat esc` shows `"x\u001b]0;owned\u0007y"`, `"b\u0001c"` and `"^?3"`: JSON's own escapes first, then DEL.
- `mlr -M cat esc` still replaces them: colour does not matter.
- `mlr put -q 'print $a' esc` sends the bytes: only record keys and values are changed.
- `snip data cat esc` sends the bytes, and the title becomes `owned`.

The rule (`pkg/colorizer/terminal_escape.go`, BSD-2-Clause): each byte below 0x20 except tab, LF and CR becomes `^` and the byte plus 0x40, and 0x7F becomes `^?`. It applies only to standard output, only when that is a terminal, so files and pipes keep every byte.

NIDX and YAML output do not use the rule in mlr's source (not measured at a terminal), so leave their bytes alone unless a measurement shows otherwise.

Suggested shape: one seam in `Formats/Abstractions` through which every other writer passes each key and value just before writing it, the identity by default. BL-705 (`-C`) then plugs into the same seam and changes no writer. `MillerSystem` says whether standard output is a terminal. The .NET API and the MCP server write to strings, so for them it is never one. CSV applies the rule before it decides on quotes; check whether PPRINT pads by the width before or after.

## Acceptance criteria

- [ ] With a fake terminal, unit tests pin the text above for DKVP, CSV, JSON and PPRINT output, and one row for each other writer that uses the seam.
- [ ] A unit test pins that `--pass-terminal-escapes`, and standard output that is not a terminal, leave every byte as it was.
- [ ] A unit test pins that `print` text is unchanged at a terminal.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5d3622b8 8f42ef8e 6985c742 45a3a303.
