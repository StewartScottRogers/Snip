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
completed: 2026-12-18
---
# BL-249 — Port Miller's bytes conversion function into Snip.Miller.Dsl.Functions

## Goal

snip's Miller DSL implements bytes() and string() of a bytes value as mlr 6.24.0 does.

## Context

Split from BL-192, which ported the rest of the conversion class (ADR-0107). pkg/bifs/types.go: bytes of a string or empty gives bytes, absent gives absent, anything else (error); strings.go: string of bytes reinterprets the bytes as UTF-8 text (string(bytes("abc")) is "abc", typed string). Register bytes in Conversion/ConversionFunctionRegistrar.cs and update its doc comment, which says bytes is not ported.

## Acceptance criteria

- [x] bytes is registered with arity 1 and gives mlr 6.24.0's measured value and type for a string, empty, absent, int, map and error.
- [x] string(bytes(x)) gives x as a string; the JSON text of a map holding bytes matches mlr.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Conversion.

## Notes

- 2026-12-18: Measured mlr 6.24.0: bytes("hi") 6869 typed bytes, bytes("") and bytes of an empty field print nothing typed bytes, bytes("1") 31 (a string literal), bytes of a field inferred as int, 3, 1.5, true, {}, [1] and int("x") are (error), bytes(absent) absent, bytes(bytes("a")) 61; string(bytes("hi")) hi typed string, string(bytes("")) empty; a map holding bytes prints {"a": "6869"} and an array ["6869"]. BytesFunction.cs ports it; string() of bytes decodes UTF-8 (TypeCastFunctions), MillerValueText quotes the hex in JSON. Measure-CodeQuality -Library Snip.Miller.Dsl.Functions.UnitLibrary: 100% line, 100% branch, 1138 members, 0 failing, worst CRAP 10.
- Not done here (outside touches): "." of bytes is (error) in mlr ("[" . bytes("") . "]" and bytes("a") . "x" both give (error)); that lives in String/DotFunction.cs, left for BL-201 or a follow-up. string() of bytes that are not valid UTF-8 (mlr keeps the raw bytes) cannot be held in a .NET string and decodes with U+FFFD.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f9d7a838 862e5fca ffa261ab.
- 2026-12-18: Doing -> Done. bytes("hi") gives 6869 typed bytes and string(bytes("hi")) gives hi, as mlr 6.24.0
