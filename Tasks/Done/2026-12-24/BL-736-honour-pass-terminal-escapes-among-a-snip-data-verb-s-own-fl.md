---
id: BL-736
title: Honour --pass-terminal-escapes among a snip data verb's own flags
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-709]
touches: [Original/Miller/Snip.Miller.UnitLibrary/VerbWiring, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerTerminalOutputTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-736 — Honour --pass-terminal-escapes among a snip data verb's own flags

## Goal

`--pass-terminal-escapes` among a verb's own flags turns the replacement of control characters off for the whole run, as in mlr 6.24.0.

## Context

Found in BL-709. Measured at a pseudo-terminal: `mlr put --pass-terminal-escapes '$z=1' f` and `mlr tee --pass-terminal-escapes o f` send the data's bytes, because the flag sets one process-wide variable. snip honours it as a main flag and in `.mlrrc` only, so it shows text: the safe side. `MillerVerbAnswer.DisablesCommands` carries `--no-shell` from a verb to the run in the same way.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: snip is on the safe side. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- With a fake terminal, unit tests pin both cases above and the flag among `join`'s.
- The BL-726 line is gone from `KnownDifferences.txt`.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): snip is on the safe side.
