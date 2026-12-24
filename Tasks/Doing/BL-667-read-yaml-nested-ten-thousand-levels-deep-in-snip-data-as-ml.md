---
id: BL-667
title: Read YAML nested ten thousand levels deep in snip data as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-625, BL-658]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Input/YamlRecordValueBuilder.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Yaml/Input, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-667 — Read YAML nested ten thousand levels deep in snip data as mlr does

## Goal

`snip data --iyaml` reads maps and lists nested 10,000 levels deep, as mlr 6.24.0 does, and no verb or writer after the reader ends the process with a stack overflow on them.

## Context

Found in BL-625. YAML input stops at 1,000 levels (`YamlRecordValueBuilder.MaximumDepth`, ADR-0253), because later steps use the call stack for each level and a stack overflow, which nothing can catch, also ends the MCP server. The YAML parser itself reads 10,000 levels, mlr's own limit. BL-658 takes the recursion out of the JSON reader and writer. `RecordFlattener`, `RecordUnflattener` and `MillerValue.DeepCopy` recurse too. `Yaml/Input/NestedSteps.cs` runs such methods with their calls on the heap. The DSL's functions also walk values: measure them, and file what overflows.

## Acceptance criteria

- [ ] Unit tests flatten, unflatten and copy a value nested 10,000 levels deep without a stack overflow, with the output mlr 6.24.0 gives.
- [ ] YAML input reads 10,000 levels, `MaximumDepth` is gone, and so is its line in `KnownDifferences.txt`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: b4c23bcc c93fea53 45a3a303.
