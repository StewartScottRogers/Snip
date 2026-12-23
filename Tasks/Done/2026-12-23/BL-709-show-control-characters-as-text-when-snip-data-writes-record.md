---
id: BL-709
title: Show control characters as text when snip data writes records to a terminal
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-426]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Box/BoxRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvLiteRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvp/DkvpRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitLibrary/Markdown/MarkdownRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Pprint/PprintRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Tsv/TsvRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Xtab/XtabRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerTerminalOutputTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten/RecordUnflattener.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten/RecordUnflattenerTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-23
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

- [x] With a fake terminal, unit tests pin the text above for DKVP, CSV, JSON and PPRINT output, and one row for each other writer that uses the seam.
- [x] A unit test pins that `--pass-terminal-escapes`, and standard output that is not a terminal, leave every byte as it was.
- [x] A unit test pins that `print` text is unchanged at a terminal.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Seam: `FieldTextStyle` in `Formats/Abstractions`, held by `RecordWriterOptions.FieldText`, with `Name`, `Value` and, for CSV's decision on quotes, `WithoutControls`. BL-705 can add colours to `Name` and `Value` and change no writer. `MillerSystem.IsTerminal` answers for the run; the .NET API and the MCP server give their own writers, so for them it is never true.
- `touches` widened, no other task in Doing names these: `FormatCatalogue` (hands the style to the JSON writers), `RecordUnflattener.cs` and its tests (below), `MillerRedirectRecordWriters.cs`, `MillerFormatSettingsTests.cs`, both `CLAUDE.md` files and `KnownDifferences.txt`.
- Measured with mlr 6.24.0 for Linux at a pseudo-terminal (`script`, in a container, `-M`), 103 command lines, each with both streams, only output, only errors, and nothing at the terminal. snip was then run on the same cases: exit codes, bytes at the terminal and bytes in pipes are the same but for the differences listed below. PPRINT, box, XTAB and aligned Markdown pad by the width before the replacement. NIDX and YAML do not use the rule; YAML's own escapes leave nothing active.
- Where mlr lets a sequence through, snip matches it: C1 controls written as UTF-8 in every format, all controls in NIDX, `print` and its kin, `tee`, `emit` and `print` redirected to stdout or stderr, DEL and C1 in `dump`, passed comments, and names quoted in error messages (a file not found, a schema change, an unknown verb or option). BL-735 decides whether snip should differ.
- Separators the user gave (`--ofs`, `--ops`, `--ors`) are written as given. The files and commands of `tee`, `tee -p`, `split` and redirects get every byte.
- Found and fixed: the auto-unflatten warning wrote a field name raw to standard error, where mlr quotes it as Go does, so a JSON run could still send an escape sequence.
- Differences left: bytes that are not UTF-8 arrive as U+FFFD, at a terminal or not (BL-640); `--pass-terminal-escapes` among a verb's own flags has no effect (BL-736); an MSYS pipe without ConPTY is not seen as a terminal (BL-734, a remaining gap). In a Git Bash window with ConPTY, snip was measured to be right.
- `print | "cat"` and `tee -p` came out in another order, or once not at all from mlr, which does not wait for the command; not a difference in the bytes.
- Checks: Test-Affected passed (11 test projects), Measure-CodeQuality found 0 failing members in both libraries, and the Miller differential tests gave 1,531 passed, 2 skipped and 1 failed: `--ifs-regex *`, where mlr.exe expands the star itself (BL-587).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5d3622b8 8f42ef8e 6985c742 45a3a303.
- 2026-12-23: Doing -> Done. At a terminal, snip data writes control characters in names and values as text, as mlr does; --pass-terminal-escapes turns that off.
