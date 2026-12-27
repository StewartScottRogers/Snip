---
id: BL-941
title: Show the control characters mlr lets through as text when snip data writes to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/FieldTextStyle.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Nidx/NidxRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Nidx, Original/Miller/Snip.Miller.UnitLibrary/MillerPassedCommentOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerTerminalOutputTests.cs, Documentation/Product/Upstreams/Miller.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.UnitLibrary/MillerMessageWriter.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRunSettings.cs, Original/Miller/Snip.Miller.UnitTests/MillerMessageWriterTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerOutputTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/IDslTextOutput.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslOutputHandlerManager.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslRedirectSeamTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslTestEnvironment.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-941 — Show the control characters mlr lets through as text when snip data writes to a terminal

## Goal

At a terminal, no text that `snip data` takes from a file can send the terminal a command, whatever the output format. To a pipe or a file every byte stays mlr's.

## Context

Decided in ADR-0415, from the measurements in BL-709 and BL-735. mlr 6.24.0 replaces C0 controls and DEL in names and values at a terminal (`FieldTextStyle`) and misses the rest. At a terminal, unless `--pass-terminal-escapes` was given:

- C1 controls (U+0080 to U+009F) in names and values become `\u009b`, in every format. That is how Go quotes them, and valid in a JSON string. Widths are measured before the replacement, as for the others.
- NIDX values go through the same replacement as the other formats, without colours. Tab, line feed and carriage return stay, as in the other formats.
- Comments passed by `--pass-comments` too.

mlr's messages on standard error, when standard error itself is a terminal and whatever `--pass-terminal-escapes` says: C0 controls but tab and line feed, DEL and C1 become text in the same notation. A carriage return just before a line feed stays. `MillerSystem.IsTerminal` asks only about standard output today.

Unchanged, because the user's own program or arguments write them: `print`, `printn`, `eprint`, `eprintn`, `dump`, `edump`, redirects of `tee`, `emit`, `print` and `dump` to stdout or stderr, separators the user gave, and what `-I` writes. So messages and `eprint`, which share standard error, must be told apart: do not wrap the stream for both.

BL-640 lets raw bytes 80 to 9F through (ADR-0420). `FieldTextStyle` writes such a byte in a name or value as `\x9b` at a terminal; NIDX, comments and messages still send it raw, so they need it too.

## Acceptance criteria

- [x] With a fake terminal, unit tests pin U+0085, U+009B and U+009D in a name and a value for DKVP, CSV, JSON, PPRINT, XTAB and NIDX, and ESC, BEL and DEL in a NIDX value and in a passed comment.
- [x] Unit tests pin that `--pass-terminal-escapes`, and output that is not a terminal, leave each of these as it was.
- [x] A unit test pins the message for a missing file whose name holds ESC and U+009B with standard error a terminal and not one.
- [x] Unit tests pin that `print`, `eprint`, `dump`, and `tee`, `emit` and `print` redirected to stdout keep ESC or U+009B as mlr writes them at a terminal.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

- `touches` widened (no task in Doing names these): standard error is split into messages (`MillerMessageWriter`) and the program's own text (`MillerOutput.ProgramError`), and the DSL's one message written through `IDslTextOutput` (a later redirect that fails to close) got `WriteErrorMessage`.
- `fmtnum`'s complaint about a format goes to standard output and quotes a format that can come from data, so at a terminal it is written as a message is.
- YAML output already escapes every control character; a test pins it.
- A Git Bash window without ConPTY gives standard error as a pipe, so messages there keep their characters, as in `snip duplicates` and `snip search`.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 34a3ba1a 5ad2682f 9f082914 cf8885f6 45a3a303 4ee1942c.
- 2026-12-26: Doing -> Done. At a terminal, C1 controls, NIDX values, passed comments and messages are written as text; pipes and files keep every byte.
