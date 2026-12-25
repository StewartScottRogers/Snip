---
id: BL-822
title: Read a prepipe command's output on after head is done as snip data reads a file
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-646]
touches: [Original/Miller/Snip.Miller.UnitLibrary/PrepipeText.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputOpener.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerEarlyStop.cs, Original/Miller/Snip.Miller.UnitTests/MillerPrepipeTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerEarlyStopTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/HeadLimitedCommandOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/CommandOutputLeftException.cs, Original/Miller/Snip.Miller.UnitLibrary/StartedCommandOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/HeadLimitedCommandOutputTests.cs, Original/Miller/Snip.Miller.UnitTests/SilentAfter.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerWindowsArgumentsDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/ThreadPoolForChildProcesses.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0321-snip-data-gives-a-prepipe-command-the-file-itself-and-stops-what-outlives-its-reading.md, Documentation/Planning/Decisions/ADR-0345-snip-data-reads-10000-records-on-after-head-is-done-then-stops.md, Documentation/Planning/Decisions/ADR-0451-snip-data-reads-a-prepipe-command-on-after-head-as-a-file-for-ten-seconds-at-most.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-822 — Read a prepipe command's output on after head is done as snip data reads a file

## Goal

`snip data --prepipe C` with `head` reads as much of a command's output as it reads of a file, so no record is lost that mlr counts or writes.

## Context

Found by BL-646 (ADR-0345), which reads files and standard input 10,000 records on after `head` is done. `PrepipeText.StopWhenIgnored` still stops a command's
output at the end of the batch in which `head` is done (ADR-0321). Measured on 5,000 DKVP records, 15 runs of mlr 6.24.0, all alike:

- `--prepipe cat put -q '@c+=1;emit $*;end{print @c}' then head -n 1 then put -q false`: mlr prints 5000, snip 500.
- `--prepipe cat --json head -n 1 then put -q 'end{print NR}'` on one list of 5,000 records: mlr prints 5000, snip 500.

`MillerEarlyStop` already decides this for every input, so `StopWhenIgnored`, `MillerInputOpener.IgnoresFurtherRecords` and its use in `MillerRun` can
probably go. A command must still be stopped once reading ends, and never be left running. One `head` stops one input in mlr, so with two commands that write
for ever mlr does not end where snip does today (ADR-0321, Consequences): decide which to keep and correct ADR-0321's text through a new ADR.

## Acceptance criteria

- [x] Both measured cases print 5000 in a unit test and in a differential test against mlr 6.24.0.
- [x] A unit test pins that a command that writes for ever is stopped after `head -n 1`, and the Miller prepipe differential tests pass on Windows and Linux.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` widened: a limit by time needs a stream of its own over the command's output and its end in the record stream, and the way a command is stopped changed (ADR-0451).
  Also the test files of the two additions below, and the ADRs, the index and the known differences. No other task in `Doing` names them.
- Decided (ADR-0451): a command is read on as a file is, and for 10 seconds at most once `head` is done; one that closed its output has 10 seconds to finish.
- No cancel race as in BL-961: a cancelled read of a command never reaches the run as a result, because `MillerCommand.Run` looks at the cancellation once more after the run, and
  a command is stopped only after the read was given up. Nothing changed there.
- Added on request: of two missing files mlr 6.24.0 names now the one, now the other (the first in 8 of 200 runs), so `CommandLineAsCmdPassesIt_MatchesMlr` failed now and then. The three
  command lines with two missing names have a test of their own, where all but one of the names exist; mlr then answered alike in 200 of 200 runs.
- Added on request: the wait for a turn does not count against `[Timeout]` (300 cases of 1 s in 22 workers passed a limit of 4 s), the wait for a pool thread does.
  `ThreadPoolForChildProcesses` starts the Miller comparison with enough threads.

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 5f7a1d78 573ea030 d006a1c9.
- 2026-12-25: Doing -> Done. snip data reads a prepipe command on after head is done as it reads a file, for 10 seconds at most, and leaves no command running
