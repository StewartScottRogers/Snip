---
id: BL-517
title: snip data writes passed comments in record order as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-256]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-517 — snip data writes passed comments in record order as mlr 6.24.0 does

## Goal

`--pass-comments` output of `snip data` comes out where mlr 6.24.0 puts it: between the records around the comment, for every format.

## Context

Found in BL-256. With `a,b\n1,2\n#x\n3,4\n`, `mlr --icsv --ojsonl --pass-comments cat` writes record 1, `#x`, record 2; `snip data` writes `#x` first. The same holds, measured, for `--icsvlite`, `--itsv` and DKVP input. The cause: `MillerRecordStream.Send` gives the readers `MillerOutput.Direct`, which is written at once, while records wait in `MillerOutput.Held`. Miller sends a passed comment down the record stream as an output string. Also measured (CSV, `"#x"` comment): `tac` and `--opprint` still write the comment first, `--ojson` writes it straight after the closing brace and before the comma (`}#x,`), and `put -q 'print NR'` keeps it in order with the printed text. Measure the join left file, `then` chains and `--records-per-batch` before pinning. Also: when a passed CSV comment ends in `Internal coding error detected at file record_reader_csv.go line 420` (exit 1), mlr loses the records of the batch in flight and Snip still writes them (`a,b\n1,2\n   #x,y\n` with `--csv-trim-leading-space --pass-comments`).

## Acceptance criteria

- [ ] The four measured inputs (CSV, CSV-lite, TSV, DKVP) give mlr 6.24.0's stdout byte for byte with `--pass-comments --ojsonl cat`, pinned by unit tests in Snip.Miller.UnitTests.
- [ ] `tac`, `--opprint`, `--ojson` and `put -q` with a passed comment match the measured output, pinned by unit tests.
- [ ] A passed CSV comment with more than one field loses the batch in flight, as mlr does, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every changed library.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e37f9d59 aab8abb7 92ea5760 c280d600.
