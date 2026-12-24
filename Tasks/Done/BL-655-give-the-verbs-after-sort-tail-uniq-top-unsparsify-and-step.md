---
id: BL-655
title: Give the verbs after sort, tail, uniq, top, unsparsify and step the NR each record was read with
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests, Original/Miller/Snip.Miller.Verbs.Join.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Join.UnitTests, Documentation/Planning/Decisions/ADR-0240-a-miller-verb-can-emit-a-record-with-a-context-of-its-own.md, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecordContextDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-655 — Give the verbs after sort, tail, uniq, top, unsparsify and step the NR each record was read with

## Goal

A verb after one that holds records sees each record's own `NR`, `FNR`, `FILENAME` and `FILENUM`, as in mlr 6.24.0.

## Context

Found by BL-629 (ADR-0240). mlr hands a held record on with its own context; these verbs call `sink.Emit(record)` late, so the next verb sees the context of the end of the stream, or of a later record. Use `IRecordSink.Emit(record, context)`, which `MillerChain` already honours.

Measured with `then put '$n=NR'` on `k=a,x=3`, `k=b,x=1`, `k=a,x=2`, `k=b,x=2`: mlr gives 1,3,4,2 after `sort -nr x`, 3,4 after `tail -n 1 -g k`, 1,2,3,4 after `uniq -a -c` and after `unsparsify`, 1,4 after `top -f x -g k -a`, and 1,2,3,4 after `step -a shift_lead -f x`. Snip gives 4 each time, and 2,3,4,4 for `step`. Matching already: `uniq -g`, `uniq -g -c`, `uniq -d`, `uniq -u`, `count-distinct`, `fill-down -f`, `nest --ivar`, `stats1`, `head`, `merge-fields`, `reshape -s`, `join --np --ul`. Not measured: `fill-down -a`, `count`, `stats2`, `step` with `ewma` or `slwin`, `join` paired and `-s`.

## Acceptance criteria

- [x] `MillerRecordContextDifferentialTests` compares `NR` and `FILENAME` after each verb named in Context, the unmeasured ones too, over two input files, and matches mlr 6.24.0.
- [x] Each verb changed has a unit test of the context it emits.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Also wrong and fixed here: `head` with a negative count, `stats2 --fit`, and `join --ul` with and without `-s`. An unpaired left record has its number in the left file as `NR` and `FNR`, that file's name, and `FILENUM` 2 whatever the main files are. `touches` was widened to the join library for that, and to ADR-0240 for its outdated consequence; no task in Doing named either.
- Matching already: `fill-down -a`, `count`, `stats2` without `--fit`, `step` with `ewma`, `join` paired. A record a verb makes itself at the end (`count`, `stats1`, `top` without `-a`, `uniq -n`) gets the context of the end of the stream.
- With `step`, a record of a group shorter than the window comes out on a later record's turn, still with its own context.
- Memory on an 89 MB DKVP file, peak private MB before and after, best of 3 alternated runs: `sort -nr x` 1,975 and 2,004; `tac` (not changed) 2,003 and 2,019; `uniq -a -c` 2,020 and 2,018. CPU time did not change.
- Miller differential tests: Windows 2,108 passed, 0 failed, 9 skipped; Linux 2,105 passed, 3 failed (two of BL-811, one of BL-789), 9 skipped.
- Not fixed here: `unsparsify --from-header` and `--only-header` never get a header (filed separately).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 9ddf7a54 8683a024 45a3a303.
- 2026-12-24: Doing -> Done. The verb after one that holds records sees each record's own NR, FNR, FILENAME and FILENUM, as in mlr 6.24.0.
