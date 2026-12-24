---
id: BL-551
title: Remove snip data's own map and array JSON rendering now that Miller's record writers do it
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-397]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerCollectionText.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerWriterSink.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerCollectionTextTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/FakeRecordWriters.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslTestEnvironment.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-551 — Remove snip data's own map and array JSON rendering now that Miller's record writers do it

## Goal

`snip data` leaves writing map and array fields to Snip.Miller.Formats' record writers, with the same output as today.

## Context

BL-397 made the DKVP, NIDX, CSV, CSV-lite, TSV, XTAB, PPRINT, box and Markdown writers write a map or array field as mlr 6.24.0's multi-line JSON (`Json/FieldValueText.cs`). `MillerCollectionText` in Snip.Miller.UnitLibrary, which `MillerWriterSink` and `MillerRedirectRecordWriters` apply before those writers, and `JsonText` in the test fake `FakeRecordWriters` (Snip.Miller.Dsl.Evaluator.UnitTests), do the same work first and are no longer needed. The fake's comment that Formats leaves this to the host is no longer true.

## Acceptance criteria

- [x] No line in `KnownDifferences.txt` is needed: the output is the same before and after.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a clean-up of our own code with the same output.

The criteria before that, none of them ticked:

- `MillerCollectionText` is deleted, `MillerWriterSink` and `MillerRedirectRecordWriters` take no collection renderer, and `FakeRecordWriters` renders no collection itself.
- The cases of `MillerCollectionTextTests` (`--no-auto-flatten` with a map and with an array) and the `tee writes maps as JSON` case of `MillerRedirectRecordWritersTests` still pass with their expected output unchanged; the former may move to a test class named after what remains.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: aaa7aa4b.
- 2026-12-24: Doing -> Done. Not built, by the rule of ADR-0395 (BL-928): a clean-up of our own code with the same output.
