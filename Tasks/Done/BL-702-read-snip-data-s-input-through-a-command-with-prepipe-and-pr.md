---
id: BL-702
title: Read snip data's input through a command with --prepipe and --prepipex
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-701]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerPrepipe.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputOpener.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/CommandRefusingProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerPrepipeTests.cs, Original/Miller/Snip.Miller.UnitTests/CommandRefusingProcessesTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/PrepipeText.cs, Original/Miller/Snip.Miller.UnitLibrary/GoCommandLine.cs, Original/Miller/Snip.Miller.UnitLibrary/StartedCommandOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/UnixCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/GoStringQuoting.cs, Original/Miller/Snip.Miller.UnitTests/GoCommandLineTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerInputOpenerTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftRecordsTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerVerbOutputsTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/OutputVerbAdapterTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Documentation/Planning/Decisions/ADR-0321-snip-data-gives-a-prepipe-command-the-file-itself-and-stops-what-outlives-its-reading.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-702 — Read snip data's input through a command with --prepipe and --prepipex

## Goal

`--prepipe`, `--prepipex`, `--prepipe-gunzip`, `--prepipe-zcat`, `--prepipe-zstdcat` and `--prepipe-bz2` read each input through a command, as mlr 6.24.0 does.

## Context

Planned in BL-426. **These flags start programs**, so:

- The command starts only through `MillerSystem.Processes`. `MillerProcesses` asks `SideEffectGate` just before it starts (ADR-0213), so a call through the MCP server starts nothing.
- `--no-shell` and `MLR_NO_SHELL` are BL-678's (Done): `MillerRun` swaps in `CommandRefusingProcesses`, which must refuse this new call too. mlr then prints `mlr: --prepipe/--prepipex are disabled by --no-shell / MLR_NO_SHELL`, exit 1, no records.
- A file name must never be able to run a command: see quoting below.

Measured with mlr 6.24.0 (`p` holds `a=1` and `a=2`):

- `--prepipe 'gzip -dc' cat gz` gives the file to the command as its standard input; the name is not on the command line. `--prepipex 'gzip -dc' cat gz` adds the name to the command line. The last of the two given wins.
- `--prepipex 'sort -r' cat < p` runs the command on standard input. `--prepipe` with standard input is not confirmed (the one try hit its time limit on a busy PC): measure it.
- A prepipe replaces `--gzin` and the file name's ending: `--prepipe cat --gzin cat gz` prints compressed bytes. `--prepipe ''` is no prepipe.
- The command's exit code is ignored: `--prepipe 'exit 3' cat p` prints nothing, exit 0. An unknown command leaves the shell's message on stderr, exit 0.
- A missing file: `--prepipe` gives `mlr: open nosuch: ...`, exit 1; `--prepipex` leaves it to the command, exit 0.
- `--prepipe 'yes a=1' head -n 1 p` ends with one record: read the output as it comes and do not wait for the command.
- join's left file goes through the main `--prepipe`, but `join --prepipe ...` is accepted and ignored.
- `--prepipe` in `.mlrrc` is refused by mlr's reader; the four named forms are allowed.

Quoting for `--prepipex` (`escapeFileNameForPopen`, `pkg/lib/file_readers.go`, BSD-2-Clause): for `sh`, single quotes, with `'` written `'\''`. For `cmd.exe`, double quotes, and a name holding any of `% ! & | < > ^ "` is refused, exit 1: `mlr: filename "pct%x" contains one of the characters %!&|<>^", which can't be passed safely to cmd.exe with --prepipex`. A name starting with `-` gets `./` or `.\` in front. Under `cmd.exe` even `--prepipex type cat "sp ace"` fails with `The system cannot find the path specified.`, exit 0, because Go escapes the quotes; compare what .NET's `ArgumentList` passes.

## Acceptance criteria

- [x] `MillerPrepipeDifferentialTests` compares the cases above with mlr byte for byte, including names holding a space, `'`, `%` and `&`, and a name starting with `-`.
- [x] Unit tests pin that with `--no-shell`, with `MLR_NO_SHELL=1` and inside `SideEffectGate.StartRefusing` no command reaches the processes, for main input and for join's left file.
- [x] A unit test pins the command line built for `sh` and for `cmd.exe` from a name holding `'; echo x'`.
- [x] The prepipe flags are gone from `MillerUnportedOptions`, and `snip --ai-help` names them as working.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` was widened: the seam is made in `MillerRun` and `MillerSystem`, the early stop is in `MillerRecordReaders` so that `MillerRecordStream.cs` (BL-517) stays untouched, `GoStringQuoting` became public for mlr's `%q`, and the interface change reached existing test fakes. No other task in Doing names these files.
- ADR-0321 has the design and the differences kept.
- Measured: `--prepipe` with standard input gives the command mlr's own standard input. mlr checks `--no-shell` before it opens the file, but the `cmd.exe` name check comes first. `head` ends a command at the end of a batch, so `NR` counts the batch.
- The example `--prepipe 'yes a=1' head -n 1 p` ends with one record under both programs; with two files mlr did not end within 20 seconds, and snip does.
- Under `cmd.exe`, mlr itself splits an unquoted argument with `'` before it reads it, and expands `*` (BL-758), so the tests give names with a quote a space too.
- With `join -s` mlr starts both files' commands at once, so which one complains first on standard error varies (14 to 11 of 25 runs); snip gave one order in 25 of 25. The test compares that case with a command whose complaint names no file.
- Not compared: macOS, and `--prepipe` through the MCP server's own process.
- Found and filed: BL-781 (a crash on Linux when a `| command` closes its input, also at the base commit, 6 of 6 runs; it fails one existing MillerEnvironmentDifferentialTests case on Linux) and BL-782.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3ac1dba3 01e02952 f28f99d4 8dfd51c1 d006a1c9.
- 2026-12-23: Doing -> Done. snip data reads its inputs, and join's left file, through --prepipe and --prepipex as mlr 6.24.0 does, compared on Windows and Linux; ADR-0321 lists the three differences kept.
