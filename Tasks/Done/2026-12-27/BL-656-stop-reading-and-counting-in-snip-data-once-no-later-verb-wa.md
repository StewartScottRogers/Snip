---
id: BL-656
title: Stop reading and counting in snip data once no later verb wants another record, as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-629]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary/IRecordSink.cs, Original/Miller/Snip.Miller.Records.UnitTests/RecordListSinkTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/BatchedSourceTransformer.cs, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary/HeadTransformer.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests/HeadVerbTests.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/SeqgenTransformer.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitTests/SeqgenVerbTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSeqgenDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0511-seqgen-stops-a-batch-after-head-is-done-and-one-more-for-each-verb-between.md, Documentation/Planning/Decisions/ADR-0240-a-miller-verb-can-emit-a-record-with-a-context-of-its-own.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-656 — Stop reading and counting in snip data once no later verb wants another record, as mlr does

## Goal

`snip data seqgen --stop 1000000000 then head -n 2` ends at once with the same output, as mlr 6.24.0 does.

## Context

Found by BL-629 (ADR-0240). mlr's verbs tell the ones before them that they want no more records (`inputDownstreamDoneChannel` in `pkg/transformers`), and the reader and `seqgen` then stop. Measured: mlr takes 0.08 s for `--stop 100000000 then head -n 2`; snip takes about 2.5 s for a stop of 1000000 and grows with it. The output is the same, so this is about time only.

Measure which verbs pass the signal on, and what mlr does about an `end` block's `NR` and about an error later in the file, before choosing how a sink says it wants no more.

## Acceptance criteria

- [x] A unit test shows that `seqgen --stop 9000000000000000000 then head -n 2` ends, with mlr's output.
- [x] Measured cases of `head` before and after `put`, `tee` in the DSL and an `end` block printing `NR` match mlr 6.24.0 in a differential test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Reading an input early (files, standard input that never ends) was already done by ADR-0345 and its tests; what was left is `seqgen` (ADR-0511).
- `touches` widened for the differential tests, the library's CLAUDE.md, KnownDifferences and the ADRs; no task in Doing names them.
- Measured: every verb passes `head`'s news back but `tee`; `end` blocks see the count in `NR`; an error later in an input is as ADR-0345 says.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: ceff0450 382ae92a 45a3a303.
- 2026-12-27: Doing -> Done. seqgen ends once head is done (ADR-0511); unit, differential and quality checks passed
