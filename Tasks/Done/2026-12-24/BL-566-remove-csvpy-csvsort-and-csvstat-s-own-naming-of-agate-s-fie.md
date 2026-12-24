---
id: BL-566
title: Remove csvpy, csvsort and csvstat's own naming of agate's FieldSizeLimitError
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-259]
touches: [Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CsvpyTool.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests/CsvpyToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvsort.UnitLibrary/CsvsortTool.cs, Original/Csvkit/Snip.Csvkit.Csvstat.UnitLibrary/CsvstatTool.cs, Original/Csvkit/Snip.Csvkit.Csvstat.UnitTests/CsvstatToolTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-566 — Remove csvpy, csvsort and csvstat's own naming of agate's FieldSizeLimitError

## Goal

Only `CsvkitExceptionHandler` names an `AgateFieldSizeLimitException` as Python does; csvpy, csvsort and csvstat pass it the exception unchanged and print what they print now.

## Context

Found by BL-259, which made `CsvkitExceptionHandler.QualifiedTypeName` name it `agate.exceptions.FieldSizeLimitError`. `CsvpyTool`, `CsvsortTool` and `CsvstatTool` each still hold an internal `AsPythonException` that wraps it in a `PythonException` first. That is now redundant, and the doc comments in csvpy and csvsort ("whose .NET name the handler would otherwise print") are no longer true.

## Acceptance criteria

- [x] No line in `KnownDifferences.txt` is needed: the output is the same before and after.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a clean-up of our own code with the same output.

The criteria before that, none of them ticked:

- No `AsPythonException` remains under `Original/Csvkit`, and its direct tests in `CsvpyToolTests.cs` and `CsvstatToolTests.cs` are removed with it.
- The existing tool tests that pin `FieldSizeLimitError` for csvpy, csvsort and csvstat pass unchanged.
- Snip.Csvkit.Csvpy.UnitLibrary, Snip.Csvkit.Csvsort.UnitLibrary and Snip.Csvkit.Csvstat.UnitLibrary meet the coverage and complexity gates.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: aaa7aa4b.
- 2026-12-24: Doing -> Done. Not built, by the rule of ADR-0395 (BL-928): a clean-up of our own code with the same output.
