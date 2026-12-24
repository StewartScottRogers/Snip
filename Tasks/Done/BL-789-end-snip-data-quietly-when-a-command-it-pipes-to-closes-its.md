---
id: BL-789
title: End snip data quietly when a command it pipes to closes its input
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-702]
touches: [Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0359-*, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-789 — End snip data quietly when a command it pipes to closes its input

## Goal

A command that `snip data` writes to may end, or close its input, early: snip then exits as mlr 6.24.0 does, with no stack trace.

## Context

Found in BL-702, measured on Linux with .NET 10.0.405. With `p` holding `a=1` and `a=2`, `mlr --from p put -q 'print | "exit 0", $a'` exits 0 and writes nothing, six times of six. `snip data` ended with exit 134 and `Unhandled exception. System.IO.IOException: Broken pipe` from `MillerProcesses.PipeWriter`, six of six. `print | "echo x", 1` in an `end` block failed the same way once. `tee -p` uses the same writer; it was not tried. Windows was not measured.

Same cause family: .NET leaves `SIGPIPE` ignored in the programs it starts, so `put 'end{print system("yes | head -n 1")}'` writes `yes: standard output: Broken pipe` on standard error under snip and nothing under mlr. `UnixCommandStart` (ADR-0321) starts `--prepipe` commands with the signal as it should be; `system`, `exec` and `| command` still use `Process.Start`. The host may cancel the run for a gone output (`OutputReaderGoneException`): keep that apart from a gone command.

## Acceptance criteria

- [x] An Integration test compares `print |`, `tee |`, `emit |` and `tee -p` to `exit 0` with mlr, exit code, stdout and stderr, with few and with 100,000 records.
- [x] An Integration test compares `system("yes | head -n 1")` and the same through `exec` with mlr off Windows.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every changed library.

## Notes

- From BL-704, on Linux x64: `seqgen --start 1 --stop 100000 then put -q 'print | "head -n 1", $i'` prints `1` in both; mlr then ends with exit 1 and `mlr: write |1: broken pipe`, snip with exit 134 and the stack trace. With `print | "true", 1` for 100,000 records mlr itself hung for minutes: do not compare that one. `MillerEnvironmentDifferentialTests.Run_ProgramAssignsAVariable_ItsCommandsSeeItAsMlrs` can fail on Linux for this cause (a race).
- 2026-12-24, from BL-705: on Linux `print | "echo x"` crashed 25 times of 25, with and without its change, so this is no rare race but an ordinary command that does not read its input. Raised to High for that.
- 2026-12-24, measured, 20 runs each on Linux and Windows (ADR-0359): mlr is quiet, exit 0, while the pipe has room for what the command did
  not read (65,536 bytes on Linux, 4,096 on Windows). Past that it hangs for two minutes and then exits 1 with `write |1: broken pipe` or
  `write |1: The pipe is being closed.` With 100,000 records one test compares with mlr itself, which takes those two minutes, and quick ones
  run snip alone against the measured text.
- The same cause made `tee -p` with a command that does not exist exit 1 where mlr exits 0 (reported from BL-655).
- `touches` widened: the writes and their end are in the evaluator's `DslOutputHandler*`, a full disk's words in `MillerDiskFiles`, and the
  run ends its commands in `MillerCommand`. No task in Doing named these files.
- `system` and `exec` also gave a failing command's output, passed its standard error on and gave it snip's input; they now do as mlr does.
- Not covered: macOS was not run. Past the pipe's size, how much of the other outputs mlr itself writes varies.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 876ca516 d6840d48 c280d600.
- 2026-12-24: Doing -> Done. snip data keeps the read end of a command's pipe as mlr does (ADR-0359). Miller differential suite: Windows 2,232 passed, 0 failed, 31 skipped; Linux 2,252 passed, 9 skipped, and the 2 failures of BL-811. Filed BL-845.
