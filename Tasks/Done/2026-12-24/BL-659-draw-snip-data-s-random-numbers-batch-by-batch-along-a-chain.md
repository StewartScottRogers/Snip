---
id: BL-659
title: Draw snip data's random numbers batch by batch along a chain, as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-616]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerSeededRandomTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSamplingVerbsDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-659 — Draw snip data's random numbers batch by batch along a chain, as mlr does

## Goal

With `--seed`, a chain in which two verbs draw random numbers gives mlr 6.24.0's output, for input of up to one batch (500 records).

## Context

Found by BL-616. mlr sends 500 records at a time (`--records-per-batch`) through a verb before the next verb sees them, so the first verb makes all its draws for a batch first. `MillerChain` sends one record at a time through the whole chain, so the draws of two verbs alternate. The generator and each verb's own draws are right; only the order between verbs differs. It was so before BL-616 for two `put`s.

Measured on `x=1` to `x=5` with `--seed 1`:

- `put '$y=urandint(1,9)' then sample -k 2`: mlr gives `x=1,y=6` and `x=2,y=9`; snip gives `x=4,y=4` and `x=2,y=9`.
- `put '$y=urandint(1,9)' then put '$z=urandint(1,9)'`: mlr's `y` is 6, 9, 6, 4, 4; snip's is 6, 6, 4, 1, 1.

A verb that draws only at the end of the stream (`bootstrap`, `shuffle`), or a chain with one verb that draws, already matches. Past one batch mlr's verbs run at the same time and draw in no fixed order: six runs of two `put`s over 20,000 records with `--seed 1` gave six different outputs, and six runs over 500 gave one. Decide what the chain does past one batch, and keep `head`'s early stop and what a DSL `print` writes ahead of the records as they are (BL-646 and BL-656 change the same files).

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only two verbs that both draw random numbers show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Both measured chains match mlr 6.24.0 in a differential test, and in a unit test in `MillerSeededRandomTests`.
- The Miller differential tests that passed before still pass, and the line about this in `KnownDifferences.txt` is gone or says only what still differs.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only two verbs that both draw random numbers show it.
