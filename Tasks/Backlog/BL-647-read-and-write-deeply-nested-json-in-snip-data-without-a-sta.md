---
id: BL-647
title: Read and write deeply nested JSON in snip data without a stack overflow
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json]
requirement: none
created: 2026-12-23
completed:
---
# BL-647 — Read and write deeply nested JSON in snip data without a stack overflow

## Goal

`snip data` reads and writes JSON nested as deeply as mlr 6.24.0 does, and never ends in .NET's stack overflow, which nothing can catch.

## Context

Found in BL-626. mlr 6.24.0 reads and writes `{"a":[[[...]]]}` with 100,000 arrays (exit 0, `--ijson --ojsonl cat`). `snip data --ijson` ends in "Stack overflow." with 5,000 (Debug build, Windows): `JsonValueParser.ParseValue` and `ParseArray` call each other, and `JsonValueWriter.WriteValue` calls itself the same way. The input can be untrusted, and through the API or the MCP server the crash ends the host. `YamlEmitter` keeps its open collections on a `Stack<T>` and shows one way. BL-633 (`json-parse`) uses this reader. Other recursion on nested values (`MillerValue.DeepCopy`, `RecordFlattener`, `RecordUnflattener`) is outside these files: measure it, and file what overflows.

## Acceptance criteria

- [ ] A unit test reads and one writes a record with 100,000 nested arrays and one with 100,000 nested maps, on one line, without a stack overflow.
- [ ] A comparison with mlr 6.24.0 of `--ijson --ojsonl cat` on 100,000 nested arrays gives the same bytes, noted here.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
