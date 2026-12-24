---
id: BL-646
title: End snip data head on input that never ends
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-620]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-646 — End snip data head on input that never ends

## Goal

`yes a=1 | snip data head -n 1` ends, as `mlr` does, without losing what mlr reads of a finite input.

## Context

Found in BL-620. `MillerRecordStream.Send` stops early only for generated input (`MillerChain.IgnoresFurtherRecords`); files and standard input are read to their end, so `head` on endless input never ends and on a huge file is slow.

mlr stops its reader too, but some batches later, and when depends on timing. Measured with `put '@c+=1;end{print @c}' then head -n 1`: files of 501 to 5,000 records were read whole in 8 of 8 runs; of 100,000 records, 23,000 to 100,000 were read. Stopping after the first batch of 500 would therefore change output, and files written by `tee >`, that mlr gives reliably. Decide how far to read on (or to stop only where nothing before `head` can tell) and record it in an ADR. mlr stops one file, then still reads the next one named.

## Acceptance criteria

- [ ] A unit test with a time limit pins that `head -n 1` ends on a `TextReader` that never ends.
- [ ] A unit test pins that `put '@c+=1;end{print @c}' then head -n 1` prints 5000 for 5,000 records on standard input.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5b36b9c7 6e445c0f d006a1c9.
