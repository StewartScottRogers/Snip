---
id: BL-888
title: Give the errors of snip data's string, regex, encoding and hashing functions mlr's reasons
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-692]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Hashing, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Hashing, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerStringErrorReasonDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-888 — Give the errors of snip data's string, regex, encoding and hashing functions mlr's reasons

## Goal

With `-x`, an error from a string, regex, encoding or hashing function names the reason mlr names.

## Context

BL-692 made `snip data -x` stop at a field that holds an error, as mlr 6.24.0 does, and gave an error value its reason (ADR-0374, `MillerError`). These functions still make `MillerValue.Error`, so snip prints `mlr: field c` where mlr prints `mlr: field c: ` and the reason. Seen in BL-692: `strlen`, `format`, `contains`, `gsub`, `gssub`, `base64_encode` and `base64_decode`. Every other function of the String and Hashing folders is to be measured too, and a slice of a string, which calls `substr1`. `.` is done.

## Acceptance criteria

- [ ] A differential test compares the reason of every function in the String and Hashing folders, for each type of operand, with mlr byte for byte.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- The wordings are in `MillerError`; mlr's are in `pkg/bifs` and `pkg/mlrval/mlrval_new.go` at v6.24.0. Some reasons name another function than the one called (`cbrt` says `atan`), so measure each: one record with a field for each function and operand compares hundreds at once, as `MillerDataErrorDifferentialTests` does.

## Log

- 2026-12-24: Created.
