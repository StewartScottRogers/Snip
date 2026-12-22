---
id: BL-397
title: Write map and array field values as mlr's multi-line JSON in Miller's non-JSON record writers
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-312]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-397 — Write map and array field values as mlr's multi-line JSON in Miller's non-JSON record writers

## Goal

Snip.Miller.Formats' DKVP, NIDX, CSV, TSV, XTAB, PPRINT and Markdown writers write a map or array field value as mlr 6.24.0 does (its multi-line JSON text, e.g. `d={\n  "x": 1\n}`) instead of throwing `A map has no single output text`.

## Context

Found in BL-312 (ADR-0164): `tee > "f", $*` and `emitf > "f", @m` hand the record writer unflattened maps (Go's tee and emitf never flatten), so `mlr put -q '$d = {"x":1}; tee > "t.txt", $*'` writes `a=1,b=2,c=hello,d={\n  "x": 1\n}` per record. The main stream auto-flattens first, which is why the writers never met a map before. BL-312's test fake `FakeRecordWriters` (Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests) renders collections as JSON before calling the Formats writers; once this lands the fake can drop that. Miller is BSD-2-Clause; see pkg/output/record_writer_*.go and Mlrval.String() for collections. Measure every output with the pinned mlr 6.24.0 (`mlr -n put 'end { tee > stdout, ... }'` cannot use $*: use `mlr put -q '$d = {...}; tee > stdout, $*'` over a small file).

## Acceptance criteria

- [x] Each of the DKVP, NIDX, CSV, TSV, XTAB, PPRINT and Markdown writers has a unit test writing a record with a map field and an array field, pinned to mlr 6.24.0's measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- `Json/FieldValueText.cs` gives the text every non-JSON writer uses: multi-line JSON for a map or an array, never quoted by `--jvquoteall` nor put on one line by `--no-jvstack` (measured). Each format then quotes or escapes it as any other value, and pads by its whole width.
- CSV-lite, box, aligned Markdown, barred PPRINT and `--xvright` XTAB were measured and pinned too.
- `snip data` still renders these fields itself before the writers (`MillerCollectionText`), so its output is unchanged; BL-551 removes that and the rendering in `FakeRecordWriters`.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 21c55e53 960668a0.
- 2026-12-22: Doing -> Done. Miller's non-JSON record writers write map and array fields as mlr 6.24.0's multi-line JSON.
