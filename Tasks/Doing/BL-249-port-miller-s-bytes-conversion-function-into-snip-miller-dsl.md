---
id: BL-249
title: Port Miller's bytes conversion function into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-248]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/BytesFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/TypeCastFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/ConversionFunctionRegistrar.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion]
requirement: none
created: 2026-12-17
completed:
---
# BL-249 — Port Miller's bytes conversion function into Snip.Miller.Dsl.Functions

## Goal

snip's Miller DSL implements bytes() and string() of a bytes value as mlr 6.24.0 does.

## Context

Split from BL-192, which ported the rest of the conversion class (ADR-0107). pkg/bifs/types.go: bytes of a string or empty gives bytes, absent gives absent, anything else (error); strings.go: string of bytes reinterprets the bytes as UTF-8 text (string(bytes("abc")) is "abc", typed string). Register bytes in Conversion/ConversionFunctionRegistrar.cs and update its doc comment, which says bytes is not ported.

## Acceptance criteria

- [ ] bytes is registered with arity 1 and gives mlr 6.24.0's measured value and type for a string, empty, absent, int, map and error.
- [ ] string(bytes(x)) gives x as a string; the JSON text of a map holding bytes matches mlr.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Conversion.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f9d7a838 862e5fca ffa261ab.
