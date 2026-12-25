---
id: BL-822
title: Read a prepipe command's output on after head is done as snip data reads a file
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-646]
touches: [Original/Miller/Snip.Miller.UnitLibrary/PrepipeText.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputOpener.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerEarlyStop.cs, Original/Miller/Snip.Miller.UnitTests/MillerPrepipeTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerEarlyStopTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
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

- [ ] Both measured cases print 5000 in a unit test and in a differential test against mlr 6.24.0.
- [ ] A unit test pins that a command that writes for ever is stopped after `head -n 1`, and the Miller prepipe differential tests pass on Windows and Linux.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 5f7a1d78 573ea030 d006a1c9.
