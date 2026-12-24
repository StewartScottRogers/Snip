---
id: BL-655
title: Give the verbs after sort, tail, uniq, top, unsparsify and step the NR each record was read with
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecordContextDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-655 — Give the verbs after sort, tail, uniq, top, unsparsify and step the NR each record was read with

## Goal

A verb after one that holds records sees each record's own `NR`, `FNR`, `FILENAME` and `FILENUM`, as in mlr 6.24.0.

## Context

Found by BL-629 (ADR-0240). mlr hands a held record on with its own context; these verbs call `sink.Emit(record)` late, so the next verb sees the context of the end of the stream, or of a later record. Use `IRecordSink.Emit(record, context)`, which `MillerChain` already honours.

Measured with `then put '$n=NR'` on `k=a,x=3`, `k=b,x=1`, `k=a,x=2`, `k=b,x=2`: mlr gives 1,3,4,2 after `sort -nr x`, 3,4 after `tail -n 1 -g k`, 1,2,3,4 after `uniq -a -c` and after `unsparsify`, 1,4 after `top -f x -g k -a`, and 1,2,3,4 after `step -a shift_lead -f x`. Snip gives 4 each time, and 2,3,4,4 for `step`. Matching already: `uniq -g`, `uniq -g -c`, `uniq -d`, `uniq -u`, `count-distinct`, `fill-down -f`, `nest --ivar`, `stats1`, `head`, `merge-fields`, `reshape -s`, `join --np --ul`. Not measured: `fill-down -a`, `count`, `stats2`, `step` with `ewma` or `slwin`, `join` paired and `-s`.

## Acceptance criteria

- [ ] `MillerRecordContextDifferentialTests` compares `NR` and `FILENAME` after each verb named in Context, the unmeasured ones too, over two input files, and matches mlr 6.24.0.
- [ ] Each verb changed has a unit test of the context it emits.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 9ddf7a54 8683a024 45a3a303.
