---
id: BL-783
title: Drop and go on by whole batches after an error in snip data's input, as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-517, BL-701]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRowLengthErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCompressedInputDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerJsonInputErrorDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerInPlaceDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerEarlyStop.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/MillerInputErrorTests.cs, Documentation/Planning/Decisions/ADR-0323-snip-data-passes-comments-down-the-record-stream.md, Documentation/Planning/Decisions/ADR-0455-snip-data-loses-whole-batches-at-an-error-in-its-input.md]
requirement: none
created: 2026-12-23
completed: 2026-12-26
---
# BL-783 — Drop and go on by whole batches after an error in snip data's input, as mlr does

## Goal

When a CSV, CSV-lite, TSV or PPRINT row has the wrong length, `snip data` drops the rest of that batch of lines and reads on, as mlr 6.24.0 does, and reports the last such error at the end. When JSON or JSON Lines input stops at an error, it prints the records of the whole batches before it and not those of the batch it was reading.

## Context

Found in BL-517, measured with mlr 6.24.0 on 5,000 rows of which row 1,200 has three fields for a header of two, `--ojsonl cat`:

- `--icsv`, `--icsvlite`, `--itsv`: mlr prints 4,700 records with the default batch and 4,999 with `--records-per-batch 1`; snip prints 1,199 with both. Message and exit code 1 are the same when one row is wrong.
- PPRINT input with `--records-per-batch 1`: each wrong row is an error of its own and the last is reported.
- Comments after the wrong row in its batch are dropped as well (`--pass-comments`).

The cause: `MillerRecordStream.TryRead` ends the input at the first `MillerFormatException`. In mlr the reader sends the error, gives up the rest of the batch and takes the next batch. A batch counts lines (rows for CSV), the header and comments included, not records. JSON and YAML readers end their input instead (BL-770 is about JSON).

Not measured: `join`'s left file with several wrong rows, and `NR` and `FNR` after the error.

BL-770 was about the JSON part and was merged into this task on 2026-12-24 (BL-928). Found in BL-701, measured with mlr 6.24.0. `bad.json` holds `{"a":1}`, `{"a":2}` and `{"a":`, a line each:
- `mlr --ijson --ojsonl cat bad.json` prints no record, then `mlr: JSON parser: unexpected premature EOF`, exit 1. snip prints both records first; message and exit code are the same.
- With `--records-per-batch 1` mlr prints both records too.
- 1,408 whole records before damaged gzip data: mlr prints 1,000, which is two batches of 500; snip prints 1,408. `--ijsonl` is the same.
- `mlr --ijson --ojsonl cat bad.gz good.json` still reads the second file.
YAML input already loses its batch: `YamlRecordReader` gathers the records itself (`ReadBatches`). With `--pass-comments`, `MillerRecordStream` already reads a whole JSON batch before it sends the first record (`InWholeBatches`), as mlr does; doing that for all JSON input is probably the fix, not tried.
Not measured: whether verbs with `end` blocks see the lost JSON records, `NR` after the error, and `join`'s left file. Measure them first.

## Acceptance criteria

- [x] `MillerRowLengthErrorDifferentialTests` compares a wrong row in the first, a middle and the last batch, for the four formats, with the default batch size and with 1, with mlr byte for byte.
- [x] Unit tests pin the records kept and the error reported, and the line of `KnownDifferences.txt` that names BL-781 is gone.
- [x] dotnet build is clean, the fast tests are green and `Measure-CodeQuality.ps1 -Library` passes every gate for each library changed.
- [x] `MillerJsonInputErrorDifferentialTests` compares the JSON cases above, for `--ijson` and `--ijsonl`, with the default batch size and with 1, with mlr byte for byte.
- [x] The line of `KnownDifferences.txt` that names BL-770 is gone, and `MillerCompressedInputDifferentialTests` compares damaged JSON that has records before the damage.

## Notes

- Decision and measurements: ADR-0455. `LineBatches` loses the rest of a batch of lines, `WholeRecordBatches` the JSON or YAML batch in hand.
- Measured first, as asked: rows that are lost do not count in `NR` and `FNR`, JSON and YAML records that are lost do, in `end` blocks and in the next file too; verbs do not see them. `join`'s left file is read a
  record at a time and stops at its first error, with `-s` too.
- `touches` widened: the reader is made and told what to do after an error in `MillerRecordReaders` and `MillerFormatSettings`; `MillerEarlyStop` counts lost batches, else endless wrong rows into `head` would never end; the `-I` cases need the
  runner in `MillerInPlaceDifferentialTests` that tidies the temporary file mlr leaves. No other task in Doing names these files.
- The line of `KnownDifferences.txt` meant by the second criterion named BL-783, not BL-781, when this task ran; it is gone, and no line names BL-781.
- One difference noted in `KnownDifferences.txt`: a wrong row and, in a later batch, a CSV quote that does not parse.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: cc7be59d 872aef71 80e559f9 822190c4 7fe5eac8.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: cc7be59d 872aef71 80e559f9 822190c4 7fe5eac8.
- 2026-12-26: Doing -> Done. Delivered: whole batches are lost at an input error, as mlr does (ADR-0455).
