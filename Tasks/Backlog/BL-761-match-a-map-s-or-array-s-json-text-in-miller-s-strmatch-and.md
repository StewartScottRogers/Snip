---
id: BL-761
title: Match a map's or array's JSON text in Miller's strmatch and strmatchx
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/RegexFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/String/RegexFunctionsTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-761 — Match a map's or array's JSON text in Miller's strmatch and strmatchx

## Goal

Miller's `strmatch` and `strmatchx` match a map or an array on the left as mlr 6.24.0 does.

## Context

Found by BL-521, measured with `mlr --ijson --ojsonl put -q 'print ...'`: `strmatch([1],"1")` and `strmatch({"y":1},"y")` are true, and `strmatchx([1],"1")` gives matched true, full_capture "1", full_start 2 and full_end 2. snip gives `(error)` for each. `strmatch([null],"")` and `strmatch([null],"n")` are true too. `=~` already matches a collection's JSON text (`Boolean/RegexMatchFunctions.cs`, `MillerValueString.Of`). JSON null on either side stays an error.

## Acceptance criteria

- [ ] Unit tests in Snip.Miller.Dsl.Functions.UnitTests pin mlr 6.24.0's measured answers of strmatch and strmatchx for a map and an array on the left, one of them nested and one holding a null.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
