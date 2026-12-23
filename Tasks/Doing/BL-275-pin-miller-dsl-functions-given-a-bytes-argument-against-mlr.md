---
id: BL-275
title: Pin Miller DSL functions given a bytes argument against mlr 6.24.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-275 — Pin Miller DSL functions given a bytes argument against mlr 6.24.0

## Goal

Every word-named Miller DSL function given a bytes argument (bytes("hi"), bytes("")) answers as the pinned mlr 6.24.0 does.

## Context

Found in BL-201. BL-248 added the bytes value kind and BL-249 the bytes function; BL-201 fixed `.`, the base64/hex encoders and decoders and the Latin-1 conversions for bytes, and pinned every function's answer to absent, empty and error arguments (MillerFunctionRegistrarsAbsentEmptyErrorTests). Functions written before the bytes kind may still treat bytes as an unknown scalar: mlr gives strlen(bytes("hi")) 2, for example. Measure each with mlr -n put 'end{r = f(bytes("hi"), ...); print typeof(r); print r}' and compare with snip, the same way BL-201's probe did for absent, empty and error.

## Acceptance criteria

- [ ] A unit test in Snip.Miller.Dsl.Functions.UnitTests calls every word-named function outside the System and HigherOrder classes with bytes("hi") and with bytes("") in each argument, and pins the type and text measured on mlr 6.24.0.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: d9698b34 73618814.
