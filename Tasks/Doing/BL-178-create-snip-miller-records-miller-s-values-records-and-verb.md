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
completed:
---
# BL-178 — Create Snip.Miller.Records: Miller's values, records and verb contract

## Goal

Snip.Miller.Records holds Miller's typed value with inference from text, the ordered record and the record-transformer contract every Miller verb implements.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Create Original/Miller/Snip.Miller.Records.UnitLibrary and Snip.Miller.Records.UnitTests with the new-project skill (one line each in Snip.slnx). Translate pkg/mlrval (type inference: decimal, hex 0x, binary 0b, octal only with -O, float forms, leading +/-; absent vs empty; int overflow to float), the ordered map of pkg/lib as the record, and the record-transformer interface of pkg/transformers (process one record or end of stream, emit to a sink, with a context carrying NR, FNR, FILENAME, FILENUM). Numbers read from input print back exactly as read; computed numbers print as Miller formats them (measure with mlr -n put 'end{print 1/3; print 2**64; print 6/2; print 7/2}'). Do not reference any other Miller part.

## Acceptance criteria

- [ ] Snip.Miller.Records.UnitLibrary and Snip.Miller.Records.UnitTests exist under Original/Miller/, each one line in Snip.slnx.
- [ ] A value inferred from text has Miller's type (int, float, string, empty, absent, map, array; boolean only from the DSL) for each form named in Context, each pinned by a unit test with the answer measured from mlr 6.24.0.
- [ ] A number read from input prints back byte for byte as read, and the computed results named in Context print as mlr 6.24.0 prints them, each pinned by a unit test.
- [ ] The ordered record keeps insertion order through put, rename and remove, and the record-transformer contract (per record, end of stream, sink, context) is public with XML documentation.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Records.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 47ede2cc f7515830 7efc2a74 d2e1b877 a0bf2cf5.
