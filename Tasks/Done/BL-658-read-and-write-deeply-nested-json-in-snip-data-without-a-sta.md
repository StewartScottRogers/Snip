---
id: BL-658
title: Read and write deeply nested JSON in snip data without a stack overflow
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerMap.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/NestedValueCopier.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-658 — Read and write deeply nested JSON in snip data without a stack overflow

## Goal

`snip data` reads and writes JSON nested as deeply as mlr 6.24.0 does, and never ends in .NET's stack overflow, which nothing can catch.

## Context

Found in BL-626. mlr 6.24.0 reads and writes `{"a":[[[...]]]}` with 100,000 arrays (exit 0, `--ijson --ojsonl cat`). `snip data --ijson` ends in "Stack overflow." with 5,000 (Debug build, Windows): `JsonValueParser.ParseValue` and `ParseArray` call each other, and `JsonValueWriter.WriteValue` calls itself the same way. The input can be untrusted, and through the API or the MCP server the crash ends the host. `YamlEmitter` keeps its open collections on a `Stack<T>` and shows one way. BL-633 (`json-parse`) uses this reader. Other recursion on nested values (`MillerValue.DeepCopy`, `RecordFlattener`, `RecordUnflattener`) is outside these files: measure it, and file what overflows.

## Acceptance criteria

- [x] A unit test reads and one writes a record with 100,000 nested arrays and one with 100,000 nested maps, on one line, without a stack overflow.
- [x] A comparison with mlr 6.24.0 of `--ijson --ojsonl cat` on 100,000 nested arrays gives the same bytes, noted here.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Touches widened to `Flatten` and three files of `Snip.Miller.Records`: a deep record is also flattened, unflattened and copied, and no other task in Doing names them.
- `--ijson --ojsonl cat` on 100,000 nested arrays: exit 0, the same 200,008 bytes from mlr 6.24.0 and snip. `--ijson --ocsv cat then put` on them, which copies and flattens: the same 200,007 bytes. On 100,000 nested maps mlr had not answered after 90 seconds; snip did.
- `--ijson --oyaml cat` on 1,000 nested arrays matches too.
- Walks left that still overflow: the DSL functions (BL-659) and the JSON text of the older verbs (BL-660).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 41f2d838 d7d9f7d0 960668a0.
- 2026-12-23: Doing -> Done. snip data reads, copies, flattens, unflattens and writes values nested 100,000 deep; the DSL and older verbs follow in BL-659 and BL-660.
