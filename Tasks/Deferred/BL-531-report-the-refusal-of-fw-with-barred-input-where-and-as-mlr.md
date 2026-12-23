---
id: BL-531
title: Report the refusal of --fw with --barred-input where and as mlr does, after verb errors and as mlr join under join -s
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.Verbs.Join.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Join.UnitTests, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftRecordsTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-531 — Report the refusal of --fw with --barred-input where and as mlr does, after verb errors and as mlr join under join -s

## Goal

`snip data` reports the refusal of fixed-width with barred input in the place and with the prefix mlr 6.24.0 uses.

## Context

BL-519 compared 556 command lines with mlr 6.24.0 and found two differences in this one error, both exit 1 on both sides:

- `--ipprint --fw --barred-input --ojson put '$x=' f1.txt`: mlr reports the DSL parse error (`mlr: cannot parse DSL expression.`); snip reports `mlr: --fixed or --fw not allowed with barred input`, because `MillerRun.RunChain` makes the reader before it builds the verbs. A bad `--ifs-regex` is reported before the DSL error by both, so only this refusal moves.
- `--icsv --ojson join -s -i pprint --fw --barred-input -j "full name" -f left.txt r.csv` (also with `--barred-input` or `--fw` as a main flag): mlr writes `mlr join: --fixed or --fw not allowed with barred input`; snip writes it with `mlr: `, which is right only without `-s`. `JoinLeftFile` does not say whether the join is sorted. A bad `--ifs-regex` has the prefix `mlr: ` in both.

## Acceptance criteria

- [ ] A unit test of the command for each of the two command lines gives mlr 6.24.0's measured output, error text and exit code, and `join` without `-s` still writes the `mlr: ` prefix.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.UnitLibrary and Snip.Miller.Verbs.Join.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
