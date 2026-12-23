---
id: BL-672
title: Infer types as mlr's -S and -A say in snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-709]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerTypeInferrer.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Verbs/DslVerbBuilder.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerFunctionContext.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/SplitFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/TypeInferringFunctionsTests.cs, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerTextInference.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTypeInferenceDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-672 — Infer types as mlr's -S and -A say in snip data

## Goal

`snip data -S` reads every field value as a string and `-A` every int as a float, as mlr 6.24.0 does.

## Context

Found in BL-633. `MillerUnportedOptions` answers both flags with "-S and -A is not yet ported", exit 2. Measured on mlr: `-S --json cat` on `{"a":10,"b":[1]}` writes `"10"` and `["1"]`, so JSON numbers become strings too; `-A` gives `typeof` float for 10 and still prints 10. `JsonText.Parse` already takes its inference from `VerbSurroundings.InferType`, so `json-parse` follows once the wiring gives it the right one; `JsonValueParser` takes an inference function too.

## Acceptance criteria

- [x] `MillerTypeInferenceDifferentialTests` compares `-S` and `-A` with mlr 6.24.0 for DKVP, CSV and JSON input, `typeof` and arithmetic in `put`, and `json-parse`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- BL-426 planned the other unported main flags and leaves `-S` and `-A` here. `MillerFormatSettings.ReaderOptions` turns the type inference into reader options, so it is in `touches`, as is `MillerAiHelp`, which lists both flags as not ported. BL-709 comes first because both change the format library.
- mlr has one type inference for the whole program, so these flags also count among the flags of `join`, `tee`, `split`, `put` and `filter` (not `put -S`), for the verbs before them too; the last wins: `.mlrrc`, main flags, then verbs in order. `-O` had the same gaps in snip (verb flags, `splita`, `splitnv`, `splitkv`, `unformat`, `clean_whitespace`, `json_parse`, `put -s`) and follows the same path now. YAML input, DSL literals and `fmtnum` do not follow the flags, as in mlr.
- `-O` read an octal number too big for 64 bits as a float; mlr gives a string. Fixed in `MillerTextInference`.
- `touches` widened: the whole `VerbWiring` folder, `MillerRun`, `MillerDslSeams` and the new `MillerTypeInferrer` for the verb flags; the function context and the functions that infer types; `MillerComparer` for an `.mlrrc` fixture. No other task in Doing names them.
- Compared with mlr by a throwaway script on Windows, exit code and both outputs: 640 runs of values, expressions and output formats over DKVP, CSV, JSON and YAML, most under each flag and each ordered pair; 569 of flags in different places and orders and of DSL functions; 804 of verbs under each flag. These ran before the octal fix; after it the differential tests of this class, `seqgen` and `gen` ran again. Differences left, none from these flags: `exp` (BL-516), `sec2gmt` past Go's range (BL-744), and `bootstrap-ci` without a seed, which is random. `sort -nf` of 28 numbers near 2^63 orders ties differently with no flag too, while two and three of them matched, so it is probably BL-274 (more than twelve groups).
- JSON nested 100,000 deep matched under both flags by hand; the test uses 20,000 levels because mlr took up to 35 s.
- Found: DSL literals from 2^63 (BL-745).
- All Miller differential tests on the final code: 1,642 passed, 2 skipped (not for Windows), 1 failed when started from PowerShell, `--ifs-regex *`, which passes from Git Bash: mlr itself expands the wildcard there (BL-746).

## Log

- 2026-12-23: Created.
- 2026-12-23: BL-426 added the dependencies and two files to `touches`.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d9487eff 45a3a303.
- 2026-12-23: Doing -> Done. snip data -S, -A and -O decide the types of the whole run as mlr does, from main flags, .mlrrc and verb flags.
