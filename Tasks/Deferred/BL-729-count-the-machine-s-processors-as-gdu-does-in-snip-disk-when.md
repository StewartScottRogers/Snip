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
completed:
---
# BL-729 — Count the machine's processors as gdu does in snip disk when a container limits the CPUs

## Goal

`snip disk` names the same largest `--max-cores` value as gdu 6.0.0 in a container with a CPU limit.

## Context

Found by BL-308 in a container started with `--cpus 3` on a machine with 22 processors: `gdu __complete -` says "at most 22", `snip disk __complete -` "at most 3", so the differential case `__complete -` fails there. .NET's `Environment.ProcessorCount` follows the container's limit; Go's processor count does not.

## Acceptance criteria

- [ ] `DynamicCompletion_AnswersTheCompletionScripts_MatchesGdu` passes in a Linux container started with `--cpus 3`.
- [ ] The log's `max cores` line matches gdu's there too, or an ADR says why not.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
