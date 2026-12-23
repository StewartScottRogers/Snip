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
completed:
---
# BL-566 — Remove csvpy, csvsort and csvstat's own naming of agate's FieldSizeLimitError

## Goal

Only `CsvkitExceptionHandler` names an `AgateFieldSizeLimitException` as Python does; csvpy, csvsort and csvstat pass it the exception unchanged and print what they print now.

## Context

Found by BL-259, which made `CsvkitExceptionHandler.QualifiedTypeName` name it `agate.exceptions.FieldSizeLimitError`. `CsvpyTool`, `CsvsortTool` and `CsvstatTool` each still hold an internal `AsPythonException` that wraps it in a `PythonException` first. That is now redundant, and the doc comments in csvpy and csvsort ("whose .NET name the handler would otherwise print") are no longer true.

## Acceptance criteria

- [ ] No `AsPythonException` remains under `Original/Csvkit`, and its direct tests in `CsvpyToolTests.cs` and `CsvstatToolTests.cs` are removed with it.
- [ ] The existing tool tests that pin `FieldSizeLimitError` for csvpy, csvsort and csvstat pass unchanged.
- [ ] Snip.Csvkit.Csvpy.UnitLibrary, Snip.Csvkit.Csvsort.UnitLibrary and Snip.Csvkit.Csvstat.UnitLibrary meet the coverage and complexity gates.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
