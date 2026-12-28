---
id: BL-706
title: Honour --nr-progress-mod and --time in snip data, and accept --load, --mload and --no-auto-unsparsify
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-705]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerChainTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerProgressAndTimeDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-706 — Honour --nr-progress-mod and --time in snip data, and accept --load, --mload and --no-auto-unsparsify

## Goal

The five main flags that need only a line or two in `snip data`'s wiring behave as in mlr 6.24.0.

## Context

Planned in BL-426. Low priority: three of them do nothing in mlr, and the other two only write to standard error.

Measured with mlr 6.24.0:

- `--load f` and `--mload f g --` do nothing for a verb chain: `--load nosuch.mlr cat in.csv` prints the records, exit 0. Only `mlr repl` and `mlr script` read them. `--mload lib.mlr` without a closing `--` makes mlr panic (exit 2); keep the answer `Snip.Miller.Options` gives.
- `--no-auto-unsparsify` does nothing: output to CSV, CSV-lite, TSV, PPRINT and XTAB is the same with and without it. In the source the option is set and never read.
- `--nr-progress-mod 2 cat in.csv in.csv` writes `NR=2 FNR=2 FILENAME=in.csv` and `NR=4 FNR=2 FILENAME=in.csv` to stderr, as each record from an input reaches the first verb. It counts records that `head -n 1` ignores, and prints nothing for `seqgen` or `-n`. Values that are not positive ints are already errors.
- `--time cat in.csv` ends with one stderr line: seconds with six decimals, then the command line, an argument holding a space or tab in single quotes: `0.002009 mlr --time --icsv --ojson put '$c = 1' in.csv`. Nothing is printed when the run fails, or for `--version`. With `-s args` it prints the command line as typed.

mlr prints its own program name there as it was started, so snip prints `snip data`. Take the time from `MillerSystem.Clock`. The differential test must compare the line with the number and the program name taken out.

## Acceptance criteria

- [x] `MillerProgressAndTimeDifferentialTests` compares the cases above with mlr.
- [x] A unit test with a fake clock pins the `--time` line, and that a failed run prints none.
- [x] The five flags are gone from `MillerUnportedOptions`, and `snip --ai-help` no longer lists them as not ported.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- `--load` and `--mload` are accepted and nothing reads their files, so they write and start nothing under any host.
- `touches` widened: `MillerComparer.cs` got `RunBothAsync` and a `time.args` fixture file for the differential test, and
  `KnownDifferences.txt` one line on where progress lines stand among later verbs' standard error. No task in Doing named either.
- `--time`'s command line was also measured: an empty argument and one with only a newline are not quoted.
- No ADR: the behaviour is mlr's.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5d580fbd 0c0c07f5 19328b6d d006a1c9.
- 2026-12-27: Doing -> Done. Delivered: progress and time lines, and the three flags that do nothing
