---
id: BL-661
title: Let skip-trivial-records relax the CSV and TSV readers, and let a Miller verb end a run with a Go panic's exit 2
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-630]
touches: [Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/VerbEntry.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/GapVerb.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/SkipTrivialRecordsVerb.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitTests/PassingVerbsTests.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerReaderOptions.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring, Original/Miller/Snip.Miller.UnitTests/MillerTrivialInputLinesTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv, Original/Miller/Snip.Miller.Formats.UnitLibrary/Tsv, Original/Miller/Snip.Miller.Formats.UnitTests/Csv, Original/Miller/Snip.Miller.Formats.UnitTests/Tsv, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecordsVerbsDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTrivialInputLinesDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-661 — Let skip-trivial-records relax the CSV and TSV readers, and let a Miller verb end a run with a Go panic's exit 2

## Goal

`snip data --icsv skip-trivial-records` reads past a blank or all-empty line that is not as long as the header, and `gap -n 0` exits 2, both as mlr 6.24.0 does.

## Context

Found by BL-630, whose verbs could not do either through `Snip.Miller.Verbs.Contracts`.

- `pkg/transformers/skip_trivial_records.go` sets the reader option `SkipTrivialRecords`, wherever the verb is in the chain. `record_reader_csv.go` and `record_reader_tsv.go` then pass over a line of another length than the header when all its fields are empty, unless ragged input is allowed. Measured on `a,b`, `1,2`, an empty line, `3,4`: `--icsv skip-trivial-records` and `--icsv cat then skip-trivial-records` give both records, exit 0; snip stops with `mlr: CSV header/data length mismatch 2 != 1 at filename t.csv row 3`, exit 1, as both programs do for `cat`. `VerbEntry.IgnoresInput` shows how an entry tells the run something about the input.
- `gap -n 0` over two records panics in mlr (`panic: runtime error: integer divide by zero`, a goroutine trace, exit 2, no output). `VerbStoppedException` always exits 1, so snip writes the first line and exits 1. ADR-0124 says how panics are answered.

## Acceptance criteria

- [x] Differential cases of `skip-trivial-records`, first and later in a chain, over CSV and TSV with a blank line and a line of empty fields of another length, match mlr 6.24.0.
- [x] A unit test shows that `snip data gap -n 0` over two records exits 2 with the panic's first line and no output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-24: `touches` narrowed from whole Miller projects to the files the change lands in. `Snip.Miller.Options.UnitLibrary/MillerReaderOptions.cs` is new in it: mlr keeps the setting among the reader options, and `join` copies them.
- `VerbStoppedException` had gained `ExitCode` before this task (ADR-0262), so `gap` only had to set it. No new ADR: every answer is mlr's, and ADR-0124 covers the panics.
- mlr copies its reader options into a `join` as it builds it, so the left file is relaxed only when `skip-trivial-records` comes before the `join` (measured). `--implicit-csv-header` with TSV, `--allow-ragged-csv-input` and CSV-lite are not relaxed.
- No main flag or `.mlrrc` line does what the verb does.
- Panics: each verb of mlr was run with its flags given 0, -1, 2, a comma, an empty word, the smallest int and nothing. Besides `gap -n 0`, snip differs for an empty word where a flag, verb or first file may stand (BL-858), in the number `top -n` and `stats1 -w` print (BL-860), and for `head` and `tail` with `-n -9223372036854775808` (ADR-0124).
- Differential tests with mlr 6.24.0: Windows 2,392 passed, 0 failed, 31 skipped; Linux x64 container 2,411 passed, 3 failed, 9 skipped. The three are not of this task: two are BL-811, one is a deadlock of mlr itself (BL-859).
- The TSV reader's byte order mark and its empty line under an implicit header are BL-857.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 82ac2a24 d79fe484 45a3a303.
- 2026-12-24: Doing -> Done. skip-trivial-records passes over trivial CSV and TSV lines of another length, and gap -n 0 exits 2 with the panic's first line, as mlr 6.24.0.
