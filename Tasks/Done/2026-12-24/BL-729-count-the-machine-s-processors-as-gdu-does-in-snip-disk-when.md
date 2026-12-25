---
id: BL-729
title: Count the machine's processors as gdu does in snip disk when a container limits the CPUs
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitTests/GduEnvironmentTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-729 — Count the machine's processors as gdu does in snip disk when a container limits the CPUs

## Goal

`snip disk` names the same largest `--max-cores` value as gdu 6.0.0 in a container with a CPU limit.

## Context

Found by BL-308 in a container started with `--cpus 3` on a machine with 22 processors: `gdu __complete -` says "at most 22", `snip disk __complete -` "at most 3", so the differential case `__complete -` fails there. .NET's `Environment.ProcessorCount` follows the container's limit; Go's processor count does not.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the largest value named by the completion in a container with a CPU limit differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `DynamicCompletion_AnswersTheCompletionScripts_MatchesGdu` passes in a Linux container started with `--cpus 3`.
- The log's `max cores` line matches gdu's there too, or an ADR says why not.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the largest value named by the completion in a container with a CPU limit differs.
