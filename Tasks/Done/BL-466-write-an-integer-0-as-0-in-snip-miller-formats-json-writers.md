---
id: BL-466
title: Write an integer -0 as 0 in Snip.Miller.Formats' JSON writers, as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/JsonMinusZeroDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-466 — Write an integer -0 as 0 in Snip.Miller.Formats' JSON writers, as mlr does

## Goal

JSON and JSON Lines output writes a field whose text is the integer `-0` as `0`, as mlr 6.24.0 does.

## Context

Found in BL-177. Measured with mlr 6.24.0: `mlr --icsv --ojsonl cat` on a CSV field `-0` writes `{"k": 0}`; snip data writes `{"k": -0}`. The same holds for JSON input (`{"n":-0}`) and for `--ojson`. Both already write `0` for `+0`, `-0x0` and `-0b0`, `-0.0` for `-0.0`, and `5` for `+5`. CSV and XTAB output keep `-0` in both programs, and `$k . "x"` gives `-0x` in both, so only the JSON writers (`JsonValueWriter`) differ.

## Acceptance criteria

- [x] A unit test in Snip.Miller.Formats.UnitTests pins the JSON text of `-0`, `+0`, `-0x0`, `-0b0`, `-0.0` and `+5` as measured above.
- [x] `Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/JsonMinusZeroDifferentialTests.cs` compares the command lines above with the pinned mlr 6.24.0 and passes, and the BL-466 line is gone from KnownDifferences.txt.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Measured again on mlr 6.24.0, also nested in arrays and maps, under `--jvquoteall` (keeps `"-0"`) and with `-O`: only an int whose text is `-0` differed. `-00` stays the string `"-00"` and `-0e0` stays as written in both programs.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 37788298 6be4ba35 afa6a2f6.
- 2026-12-22: Doing -> Done. JSON and JSON Lines output write an integer -0 as 0, as mlr 6.24.0 does
