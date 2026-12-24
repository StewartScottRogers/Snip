---
id: BL-667
title: Read YAML nested ten thousand levels deep in snip data as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-625, BL-658]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Input/YamlRecordValueBuilder.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Yaml/Input, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerYamlInputDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0253-miller-yaml-input-decodes-in-two-steps-on-the-heap-with-limits-of-its-own.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-667 — Read YAML nested ten thousand levels deep in snip data as mlr does

## Goal

`snip data --iyaml` reads maps and lists nested 10,000 levels deep, as mlr 6.24.0 does, and no verb or writer after the reader ends the process with a stack overflow on them.

## Context

Found in BL-625. YAML input stops at 1,000 levels (`YamlRecordValueBuilder.MaximumDepth`, ADR-0253), because later steps use the call stack for each level and a stack overflow, which nothing can catch, also ends the MCP server. The YAML parser itself reads 10,000 levels, mlr's own limit. BL-658 takes the recursion out of the JSON reader and writer. `RecordFlattener`, `RecordUnflattener` and `MillerValue.DeepCopy` recurse too. `Yaml/Input/NestedSteps.cs` runs such methods with their calls on the heap. The DSL's functions also walk values: measure them, and file what overflows.

## Acceptance criteria

- [x] Unit tests flatten, unflatten and copy a value nested 10,000 levels deep without a stack overflow, with the output mlr 6.24.0 gives.
- [x] YAML input reads 10,000 levels, `MaximumDepth` is gone, and so is its line in `KnownDifferences.txt`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-24: BL-658, BL-660, BL-663, BL-664 and BL-687 had already taken the recursion out of every later step, so only the limit had to go. ADR-0253 is corrected; no new ADR.
- Probed through the .NET API on a 256 KB stack, one child process a case, with values of 9,998 maps and lists: about 110 verb command lines, 97 DSL programs and every ported writer, flattened or not. No process ended in a stack overflow. Aliases make lists 99,900 and maps 40,000 levels deep; those passed too, or stopped with a message.
- mlr reads 10,000 levels of one style and refuses 10,001. Its time grows steeply for maps, so the differential tests nest maps 1,500 deep and lists 10,000.
- Size: a value of n levels with a field on each is flattened to about n² characters, in mlr too (2,000 levels: 4,014,004 bytes from both). Indented text (`--ojson`, `json_stringify($a, true)`, `grep`) also grows with the square: 60 KB of YAML gave 600 MB. JSON input already did that; BL-818 bounds memory for the MCP server.
- Cancelling the call half way harms nothing, but `snip data` runs on to its end (BL-719).
- Shallow records are as fast as before: 15 MB of YAML, best of ten alternated runs, 9.05 s of processor time before and 9.02 s after. JSON of 107 MB: 8.13 s and 7.70 s.
- `touches` widened by the YAML input differential tests and ADR-0253, which no other task in Doing names. BL-846 filed for the text of `json-stringify --jvstack`.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: b4c23bcc c93fea53 45a3a303.
- 2026-12-24: Doing -> Done. snip data reads YAML nested as deeply as mlr 6.24.0 does, and no verb, writer or DSL function after the reader overflows the stack.
