---
id: BL-178
title: Create Snip.Miller.Records: Miller's values, records and verb contract
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-027]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-178 — Create Snip.Miller.Records: Miller's values, records and verb contract

## Goal

Snip.Miller.Records holds Miller's typed value with inference from text, the ordered record and the record-transformer contract every Miller verb implements.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Create Original/Miller/Snip.Miller.Records.UnitLibrary and Snip.Miller.Records.UnitTests with the new-project skill (one line each in Snip.slnx). Translate pkg/mlrval (type inference: decimal, hex 0x, binary 0b, octal only with -O, float forms, leading +/-; absent vs empty; int overflow to float), the ordered map of pkg/lib as the record, and the record-transformer interface of pkg/transformers (process one record or end of stream, emit to a sink, with a context carrying NR, FNR, FILENAME, FILENUM). Numbers read from input print back exactly as read; computed numbers print as Miller formats them (measure with mlr -n put 'end{print 1/3; print 2**64; print 6/2; print 7/2}'). Do not reference any other Miller part.

## Acceptance criteria

- [x] Snip.Miller.Records.UnitLibrary and Snip.Miller.Records.UnitTests exist under Original/Miller/, each one line in Snip.slnx.
- [x] A value inferred from text has Miller's type (int, float, string, empty, absent, map, array; boolean only from the DSL) for each form named in Context, each pinned by a unit test with the answer measured from mlr 6.24.0.
- [x] A number read from input prints back byte for byte as read, and the computed results named in Context print as mlr 6.24.0 prints them, each pinned by a unit test.
- [x] The ordered record keeps insertion order through put, rename and remove, and the record-transformer contract (per record, end of stream, sink, context) is public with XML documentation.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Records.UnitLibrary passes every gate.

## Notes

- Built from measurements of the pinned mlr 6.24.0 (no Go source read this run). Public surface:
  `MillerValue` (+ `MillerValueKind`), `MillerNumberFormatter`, `MillerMap` (both a record and a
  map value, as Miller's Mlrmap), `IRecordTransformer`, `IRecordSink`, `RecordListSink`,
  `RecordContext` (NR, FNR, FILENAME, FILENUM). Inference lives in internal `MillerTextInference`.
- Measured and pinned: hex ints parse as 64-bit unsigned (`0xffffffffffffffff` is -1,
  `-0xffffffffffffffff` is 1); binary and octal only up to 2^63-1 (beyond is a string); a decimal
  int with a leading zero (`007`, `-01`, `00`) is a string unless `-O`, where it is octal, or
  decimal when it has an 8 or 9 (`08` is 8); leading-zero floats (`00.5`, `007e1`) are floats;
  `Inf`, `NaN`, `1_000`, `0x1p3` and `1e400` are strings; `1e-400` is a float; decimal ints past
  64 bits are floats. `typeof(true)` is `boolean`; absent prints nothing, error prints `(error)`.
- Computed floats print as Go's `FormatFloat(f, 'f', -1, 64)` (shortest round-trip digits, no
  exponent: `2**64` is `18446744073709552000`, `1e-300*1` prints 300 places), `+Inf`, `-Inf`,
  `NaN`, `-0`.
- `rename a,c` with `c` present: `c` takes the value in its own place and `a` goes, so
  `rename a,a` removes `a` (measured). `PutAtStart` replaces in place when present (measured
  with `cat -n`).
- Defaults taken: values are inferred eagerly when made from text (simpler than Miller's lazy
  inference, same answers); a computed number's text is formatted on first use; map and array
  values have no `OutputText` (the output format writes them) and throw
  `InvalidOperationException`. Arithmetic overflow (int to float on `+`, `*`) belongs to the DSL
  functions part, not here.
- Snip.slnx: `dotnet sln add` also wrote empty parent `<Folder>` lines; removed, so only the two
  project lines are added.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Records.UnitLibrary: 100% line, 100% branch,
  0 failing members (after splitting the inference methods under complexity 10). 154 unit tests;
  full solution build clean, fast tests exit 0. Tests are in memory only, so platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 47ede2cc f7515830 7efc2a74 d2e1b877 a0bf2cf5.
- 2026-12-17: Doing -> Done. Snip.Miller.Records holds Miller's typed value with measured inference and number output, the ordered map record and the record-transformer contract
