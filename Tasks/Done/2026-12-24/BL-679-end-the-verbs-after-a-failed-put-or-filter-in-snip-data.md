---
id: BL-679
title: End the verbs after a failed put or filter in snip data
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-619]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerFailedVerbDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-679 — End the verbs after a failed put or filter in snip data

## Goal

When a `put` or `filter` statement fails, the verbs after it end and emit what they hold, as in mlr 6.24.0.

## Context

Found in BL-619 (ADR-0255). `--icsv --ojson put 'if (NR==2) {int x = "a"}' then tail in.csv` prints the first record in mlr and nothing in snip; both exit 1 with the same message. `tee` and `split` already do it: `MillerRecordStream.EndAfterFailedVerb`. The branch for a `MillerDslException` with `WritesEarlierOutput` ends only the writer.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the output beside an error differs; message and exit code are the same. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- That command line, and one with `then put 'end{...}'` after the failing verb, match mlr in `MillerFailedVerbDifferentialTests` and in a unit test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the output beside an error differs; message and exit code are the same.
