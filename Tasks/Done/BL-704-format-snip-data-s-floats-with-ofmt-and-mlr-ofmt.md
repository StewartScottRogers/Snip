---
id: BL-704
title: Format snip data's floats with --ofmt and MLR_OFMT
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-703]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonValueWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerNumberFormat.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/NumberFormatFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerFloatOutputFormatTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerFloatOutputFormatDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerFloatOutputFormatter.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections/MillerJsonEncoder.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/CountingFunctions.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonValueParser.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats1/CountingAccumulators.cs, Documentation/Planning/Decisions/ADR-0341-a-float-format-belongs-to-its-snip-data-run-and-has-a-longest-size.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-704 — Format snip data's floats with --ofmt and MLR_OFMT

## Goal

`--ofmt`, `--ofmte`, `--ofmtf`, `--ofmtg` and `MLR_OFMT` format every float `snip data` turns into text, as mlr 6.24.0 does.

## Context

Planned in BL-426. Measured with mlr 6.24.0 on CSV `a,b` / `1,0.1234567` / `2,3`, with `--icsv --ojson`:

- `--ofmt %.3f cat` prints `0.123` for `b`: floats read from the input are formatted too, not only computed ones. Ints and strings are not. `%.3lf` means `%.3f`; `%.3e` gives `1.235e-01`; `%d` gives `0`; `%s` changes nothing; an empty format is none.
- The format is applied when a float becomes text, not only on output: `$b . "x"` is `"0.123x"`, `string($b)` and `format("{}",$b)` give `0.123`, and `6 . 0.5` gives `"60.500"`. `$b == 0.1234567` is still true: numbers keep their value. `print`, `dump`, `emit`, `tee` and floats inside maps and arrays are formatted.
- `fmtnum($b,"%.5f")` printed as `0.123`: its result is a float and is formatted again. `strlen($b)` gave `(error)`.
- `%.3fX`, `%08.3lf`, `%5d` and `%'.3f` left `0.1234567` in JSON output. Perhaps only because the text is then not a JSON number: measure with DKVP.
- `--ofmt abc` prints `mlr: unhandled format string "abc": no leading "%"` on stdout and on stderr, exit 1, and `%.3f %.3f` the same with `needs no "%" after the first` (BL-250 covers this double print for `fmtnum`).
- `MLR_OFMT=%.2f` works alone; `--ofmt` wins over it. With `-S` nothing is a float, so nothing changes.

mlr does this in `Mlrval.String()` through one global formatter (`pkg/mlrval/mlrval_output.go`, BSD-2-Clause); `OriginalString()` skips it. snip's counterpart is `MillerValue.OutputText`, used in some sixty files. A static would leak from one run to another in the .NET API and the MCP server, so use a scope that follows the run, as `SideEffectGate` does, and record the choice in an ADR. The formatter is `MillerNumberFormat` in `Snip.Miller.Dsl.Functions`, which `Snip.Miller.Records` cannot reference: pass it in as a delegate. A run without the flag must not get slower.

## Acceptance criteria

- [x] `MillerFloatOutputFormatDifferentialTests` compares every case above with mlr byte for byte, with JSON, CSV and DKVP output.
- [x] A unit test pins that two runs at the same time in one process with different formats do not affect each other, and that a run after them formats nothing.
- [x] `--ofmt` is gone from `MillerUnportedOptions`, and `snip --ai-help` names it and `MLR_OFMT` as working.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` was widened: mlr applies the format wherever a float becomes text, and `minlen`, `maxlen`, `distinct_count`, `mode` and `antimode` use the text it was read from, so the counting functions, the stats1 accumulators, the JSON encoder and the JSON number check changed too. No other task in `Doing` named them.
- Differential tests with mlr 6.24.0: Windows 1,993 passed, 0 failed, 9 skipped (other platforms); Linux x64 container 1,990 passed, 3 failed, 9 skipped. The three failures are not of this task: BL-789 (one, a race) and BL-803 (two).
- Without the flag, 300,000 records, best processor time of seven alternated runs, before and after: `--icsv --ojson cat` 2.81 s and 2.91 s, `--csv cat` 1.88 s and 1.91 s, `put` 4.52 s and 4.56 s. The runs of one build differ by more than that.
- The MCP server's memory: BL-801.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c50f2c24 7de3f6f2 87ccadef 45a3a303.
- 2026-12-23: Doing -> Done. snip data formats floats with --ofmt and MLR_OFMT as mlr 6.24.0 does; ADR-0341.
