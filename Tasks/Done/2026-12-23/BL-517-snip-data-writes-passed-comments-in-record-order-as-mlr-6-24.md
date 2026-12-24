---
id: BL-517
title: snip data writes passed comments in record order as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-256]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerPassedCommentOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerStopException.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/BatchedSourceTransformer.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftRecordsTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerPassedCommentOutputTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordReader.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Xtab/XtabRecordReader.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPassedCommentsDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0323-snip-data-passes-comments-down-the-record-stream.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-517 — snip data writes passed comments in record order as mlr 6.24.0 does

## Goal

`--pass-comments` output of `snip data` comes out where mlr 6.24.0 puts it: between the records around the comment, for every format.

## Context

Found in BL-256. With `a,b\n1,2\n#x\n3,4\n`, `mlr --icsv --ojsonl --pass-comments cat` writes record 1, `#x`, record 2; `snip data` writes `#x` first. The same holds, measured, for `--icsvlite`, `--itsv` and DKVP input. The cause: `MillerRecordStream.Send` gives the readers `MillerOutput.Direct`, which is written at once, while records wait in `MillerOutput.Held`. Miller sends a passed comment down the record stream as an output string. Also measured (CSV, `"#x"` comment): `tac` and `--opprint` still write the comment first, `--ojson` writes it straight after the closing brace and before the comma (`}#x,`), and `put -q 'print NR'` keeps it in order with the printed text. Measure the join left file, `then` chains and `--records-per-batch` before pinning. Also: when a passed CSV comment ends in `Internal coding error detected at file record_reader_csv.go line 420` (exit 1), mlr loses the records of the batch in flight and Snip still writes them (`a,b\n1,2\n   #x,y\n` with `--csv-trim-leading-space --pass-comments`).

## Acceptance criteria

- [x] The four measured inputs (CSV, CSV-lite, TSV, DKVP) give mlr 6.24.0's stdout byte for byte with `--pass-comments --ojsonl cat`, pinned by unit tests in Snip.Miller.UnitTests.
- [x] `tac`, `--opprint`, `--ojson` and `put -q` with a passed comment match the measured output, pinned by unit tests.
- [x] A passed CSV comment with more than one field loses the batch in flight, as mlr does, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every changed library.

## Notes

- `touches` widened: the comment writer is a class of its own, and `join`'s left file, `seqgen` in a chain, the XTAB and CSV readers and the error that ends the run at once also decide what comes out. No task in Doing named these files.
- Decisions and measurements: ADR-0323. Comments go to the held output in their place; for JSON they come before the records of their batch.
- Also fixed, because comments before it were lost otherwise: when `join`'s left file fails, the output before it is kept and the later verbs end, as in mlr.
- Compared with mlr 6.24.0 on Windows: 1,295 command lines (standard output, standard error, exit code, files written) over CSV, CSV-lite, TSV, DKVP, NIDX, PPRINT, barred PPRINT, Markdown, XTAB, JSON and JSON Lines input, 12 output forms, 26 verb chains, and `--records-per-batch` 1 and the default. The rest that differ: `join -s` and XTAB left files (mlr crashes, ADR-0323), rows of the wrong length (BL-783), bytes that are not UTF-8 (BL-640), output mlr loses in its buffer (`KnownDifferences.txt`), and `--ofmt`, not yet ported. After `head`, inputs of more than one batch differ, as mlr's own output varies.
- A file of 1.27 GB of comments peaked at 153 MB (DKVP), 378 MB (XTAB) and 382 MB (JSON), the same as one of 425 MB within 12 MB.
- `-I` is not yet ported (BL-703): snip refuses it, exit 2, and the file is unchanged. mlr writes the comments into the file; noted in BL-703.
- BL-770 has another cause than the CSV case here; see its notes.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e37f9d59 aab8abb7 92ea5760 c280d600.
- 2026-12-23: Doing -> Done. snip data passes comments in mlr's order for every input format that has them
