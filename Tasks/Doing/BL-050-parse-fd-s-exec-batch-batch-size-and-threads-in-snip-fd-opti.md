---
id: BL-050
title: Parse fd's --exec-batch, --batch-size and --threads in Snip.Fd.Options
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-009]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests/ExecOptionParsingTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-050 — Parse fd's --exec-batch, --batch-size and --threads in Snip.Fd.Options

## Goal

`FdCommandLineParser` accepts fd 10.5.2's `-X`/`--exec-batch <cmd>...`, `--batch-size <size>` and `-j`/`--threads <num>` into `FdOptions`, with fd's own errors for bad values and for `-x` given with `-X`, instead of "not yet ported".

## Context

Found by BL-048 (wiring `-x`/`-X` into `snip find`): the catalogue parses only `--exec` (`FdOptionCatalogue.cs`, `FdOptionKind.Command`); `exec-batch`, `batch-size` and `threads` sit in its not-yet-ported list. BL-048 needs `FdOptions` to carry the batch commands, the batch size (fd's default 0, no limit) and the thread count (fd's default: the number of logical CPUs) to call `FdExecRunner.RunBatchesAsync` and `RunForEachResultAsync`. Measure each error text and exit code with the pinned fd 10.5.2 (`Get-UpstreamBinaries.ps1`) before pinning it: a non-number or zero `--threads`, a non-number `--batch-size`, `-x` together with `-X`, `--batch-size` without `-X`, and `-X` with no command. Remove the three names from the not-yet-ported list.

## Acceptance criteria

- [ ] `snip find -X echo`, `--exec-batch`, `--batch-size 2` and `-j 4`/`--threads 4` parse into `FdOptions` (tests in `ExecOptionParsingTests.cs`).
- [ ] Each invalid form listed under Context gives fd 10.5.2's exit code and stderr bytes, measured against the pinned binary and pinned in a unit test.
- [ ] Measure-CodeQuality.ps1 passes for `Snip.Fd.Options.UnitLibrary`.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 12f84495 fbe2386d 7b7c09e2.
