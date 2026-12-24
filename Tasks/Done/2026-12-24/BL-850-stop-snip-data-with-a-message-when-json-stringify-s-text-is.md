---
id: BL-850
title: Stop snip data with a message when json-stringify's text is longer than a .NET string
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-667]
touches: [Original/Miller/Snip.Miller.Verbs.Nesting.UnitLibrary/JsonStringifyVerb.cs, Original/Miller/Snip.Miller.Verbs.Nesting.UnitTests/JsonStringifyVerbTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-850 — Stop snip data with a message when json-stringify's text is longer than a .NET string

## Goal

`json-stringify --jvstack` of a value whose indented text is longer than a .NET string can be stops with exit 1 and the message of `MillerTextTooLongException`, as `json_stringify($a, true)` does, before the text is made.

## Context

Found by BL-667. A list nested 100,000 deep, which YAML aliases or JSON give, took 4 GB and ended in .NET's `OutOfMemoryException` ("Insufficient memory to continue the execution of the program"). It can be caught, so the MCP server lives on. `MillerValueString.CodePointLengthOf` counts a text without making it, and `MillerRecordStream` turns the exception into mlr's kind of message. BL-694 is the same for `grep`, `split -g` and `nest --implode`.

## Acceptance criteria

- [x] BL-694 holds this task's work and criteria.

## Notes

Merged into BL-694 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- A unit test shows `json-stringify --jvstack` throwing `MillerTextTooLongException` for a list nested 100,000 deep, before any text is made.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6a03b7c4.
- 2026-12-24: Doing -> Done. Not built: merged into BL-694 (ADR-0395, BL-928).
