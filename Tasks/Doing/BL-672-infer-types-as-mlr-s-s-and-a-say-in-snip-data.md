---
id: BL-672
title: Infer types as mlr's -S and -A say in snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-709]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/FamilyVerbSurroundings.cs, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerTextInference.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTypeInferenceDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-672 — Infer types as mlr's -S and -A say in snip data

## Goal

`snip data -S` reads every field value as a string and `-A` every int as a float, as mlr 6.24.0 does.

## Context

Found in BL-633. `MillerUnportedOptions` answers both flags with "-S and -A is not yet ported", exit 2. Measured on mlr: `-S --json cat` on `{"a":10,"b":[1]}` writes `"10"` and `["1"]`, so JSON numbers become strings too; `-A` gives `typeof` float for 10 and still prints 10. `JsonText.Parse` already takes its inference from `VerbSurroundings.InferType`, so `json-parse` follows once the wiring gives it the right one; `JsonValueParser` takes an inference function too.

## Acceptance criteria

- [ ] `MillerTypeInferenceDifferentialTests` compares `-S` and `-A` with mlr 6.24.0 for DKVP, CSV and JSON input, `typeof` and arithmetic in `put`, and `json-parse`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- BL-426 planned the other unported main flags and leaves `-S` and `-A` here. `MillerFormatSettings.ReaderOptions` turns the type inference into reader options, so it is in `touches`, as is `MillerAiHelp`, which lists both flags as not ported. BL-709 comes first because both change the format library.

## Log

- 2026-12-23: Created.
- 2026-12-23: BL-426 added the dependencies and two files to `touches`.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d9487eff 45a3a303.
