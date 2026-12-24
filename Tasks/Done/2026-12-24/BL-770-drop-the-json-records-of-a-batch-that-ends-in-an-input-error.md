---
id: BL-770
title: Drop the JSON records of a batch that ends in an input error, as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-701]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCompressedInputDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerJsonInputErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-770 — Drop the JSON records of a batch that ends in an input error, as mlr does

## Goal

When JSON or JSON Lines input stops at an error, `snip data` prints the records of the whole batches before it and not those of the batch it was reading, as mlr 6.24.0 does.

## Context

Found in BL-701, measured with mlr 6.24.0. `bad.json` holds `{"a":1}`, `{"a":2}` and `{"a":`, a line each:

- `mlr --ijson --ojsonl cat bad.json` prints no record, then `mlr: JSON parser: unexpected premature EOF`, exit 1. snip prints both records first; message and exit code are the same.
- With `--records-per-batch 1` mlr prints both records too.
- 1,408 whole records before damaged gzip data: mlr prints 1,000, which is two batches of 500; snip prints 1,408. `--ijsonl` is the same.
- `mlr --ijson --ojsonl cat bad.gz good.json` still reads the second file.

YAML input already loses its batch: `YamlRecordReader` gathers the records itself (`ReadBatches`).

Not measured: whether verbs with `end` blocks see the lost records, `NR` after the error, and `join`'s left file. Measure them first.

## Acceptance criteria

- [x] BL-783 holds this task's work and criteria.

## Notes

- From BL-517: with `--pass-comments`, `MillerRecordStream` already reads a whole JSON batch before it sends the first record (`InWholeBatches`), and so loses the batch an error ends, as mlr does. Doing that for all JSON input is probably this task's fix; it was not tried. The CSV case of BL-517, a passed comment of more than one field, has another cause: mlr ends its whole program there.

Merged into BL-783 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- `MillerJsonInputErrorDifferentialTests` compares the cases above, for `--ijson` and `--ijsonl`, with the default batch size and with 1, with mlr byte for byte.
- The line of `KnownDifferences.txt` that names BL-770 is gone, and `MillerCompressedInputDifferentialTests` compares damaged JSON that has records before the damage.
- dotnet build is clean, the fast tests are green and `Measure-CodeQuality.ps1 -Library` passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0c08225f.
- 2026-12-24: Doing -> Done. Not built: merged into BL-783 (ADR-0395, BL-928).
