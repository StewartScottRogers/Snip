---
id: BL-238
title: Give Miller values a null kind for JSON null
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-183]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValueKind.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonNull.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonValueWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonRecordReader.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Json]
requirement: none
created: 2026-12-17
completed:
---
# BL-238 — Give Miller values a null kind for JSON null

## Goal

A JSON `null` read by Snip.Miller.Formats is a Miller value of its own null kind, printing `null` and named as mlr 6.24.0 names it, instead of the shared string `JsonNull.Value`.

## Context

BL-183 (ADR-0099) reads JSON `null` as one shared string value `JsonNull.Value` because `MillerValueKind` has no null. mlr 6.24.0 measured: `mlr --ijson --ojsonl put '$t=typeof($g)'` on `{"g":null}` gives `"t": "empty"`-style type naming that differs from a string (measure the exact name with the pinned binary before pinning it); DKVP prints `g=null`; JSON writes `null` unquoted, and `--jvquoteall` writes `"null"`. Add the kind in Snip.Miller.Records, have the JSON reader produce it and the JSON writer recognise it by kind, and drop `JsonNull` or make it return the new value.

## Acceptance criteria

- [ ] `MillerValueKind` has a null kind whose type name matches mlr 6.24.0's `typeof` of a JSON null, measured with the pinned binary and pinned by a unit test.
- [ ] The JSON reader gives that kind for `null`, and every existing JSON reader and writer unit test still passes unchanged.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Records.UnitLibrary,Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: ad0ddd5a f00c9c37 c30b4689.
