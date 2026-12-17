---
id: BL-050
title: Parse fd's --exec-batch, --batch-size and --threads in Snip.Fd.Options
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-009]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests/ExecOptionParsingTests.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsageErrors.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsedArguments.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/UnsignedValueParser.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-050 — Parse fd's --exec-batch, --batch-size and --threads in Snip.Fd.Options

## Goal

`FdCommandLineParser` accepts fd 10.5.2's `-X`/`--exec-batch <cmd>...`, `--batch-size <size>` and `-j`/`--threads <num>` into `FdOptions`, with fd's own errors for bad values and for `-x` given with `-X`, instead of "not yet ported".

## Context

Found by BL-048 (wiring `-x`/`-X` into `snip find`): the catalogue parses only `--exec` (`FdOptionCatalogue.cs`, `FdOptionKind.Command`); `exec-batch`, `batch-size` and `threads` sit in its not-yet-ported list. BL-048 needs `FdOptions` to carry the batch commands, the batch size (fd's default 0, no limit) and the thread count (fd's default: the number of logical CPUs) to call `FdExecRunner.RunBatchesAsync` and `RunForEachResultAsync`. Measure each error text and exit code with the pinned fd 10.5.2 (`Get-UpstreamBinaries.ps1`) before pinning it: a non-number or zero `--threads`, a non-number `--batch-size`, `-x` together with `-X`, `--batch-size` without `-X`, and `-X` with no command. Remove the three names from the not-yet-ported list.

## Acceptance criteria

- [x] `snip find -X echo`, `--exec-batch`, `--batch-size 2` and `-j 4`/`--threads 4` parse into `FdOptions` (tests in `ExecOptionParsingTests.cs`).
- [x] Each invalid form listed under Context gives fd 10.5.2's exit code and stderr bytes, measured against the pinned binary and pinned in a unit test.
- [x] Measure-CodeQuality.ps1 passes for `Snip.Fd.Options.UnitLibrary`.

## Notes

- Measured with the pinned fd 10.5.2 (Windows build): `--threads` is NonZeroUsize ("number would be zero for non-zero type"), `--batch-size` usize; `-x` with `-X` is a clap conflict naming the one given first, usage line = used options without the other; `--batch-size` without `-X` is "the following required arguments were not provided:\n  --exec-batch <cmd>...", usage line prefixed by that token, and fd accepts `--batch-size` beside `-x` (exit 0). All pinned in `ExecOptionParsingTests`. Decision recorded in ADR-0027.
- `Threads` is `ulong?` (null = fd default, logical CPUs, left for BL-048 to compute so the parser reads no machine state); `BatchSize` is `ulong`, default 0.
- Touches widened (no task in Doing names these files): the checks need FdCommandLineReader, FdUsageErrors, FdUsedArguments and UnsignedValueParser; FdCommand.cs (+ FdCommandTests) so `snip find -X` still answers "not yet ported" instead of ignoring the command until BL-048 runs it; FdAiHelp.cs to list `-j`/`--threads`.
- Measure-CodeQuality: 0 failing members for Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary. Tests are pure parsing, platform-neutral; CI criterion met by keeping it so.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 12f84495 fbe2386d 7b7c09e2.
- 2026-12-17: Doing -> Done. FdOptions carries -X/--exec-batch, --batch-size and -j/--threads with fd 10.5.2's errors for bad values, -x with -X and --batch-size without -X
