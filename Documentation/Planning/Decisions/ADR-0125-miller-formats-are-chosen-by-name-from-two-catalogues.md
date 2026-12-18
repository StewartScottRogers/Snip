# ADR-0125: Miller's readers and writers are chosen by format name from two catalogues

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-187)

## Context

BL-187 finishes `Snip.Miller.Formats`: the command must pick a reader and a writer by the names
Miller's main flags leave in the input and output format (`Snip.Miller.Options` turns `--icsv`,
`--c2p`, `-i md`, `--io tsv` and the rest into `csv`, `pprint`, `markdown`, `tsv`...). Go Miller does
this in `input.Create` and `output.Create` (pkg/input/record_reader_factory.go,
pkg/output/record_writer_factory.go at v6.24.0), a switch on the exact name. Measured on the pinned
mlr 6.24.0:

- An input name it does not know fails with `mlr: unrecognized input format "usv"` and exit 1;
  names are case-sensitive (`CSV` fails) and `jsonl` is not an input name (`--ijsonl` leaves `json`).
- An output name it does not know fails with `mlr: output file format "usv" not found` and exit 1;
  `gen` is an input name only.
- Both factories accept `md` beside `markdown`.
- mlr also knows `dkvpx`, `yaml`, `dcf`, `recutils`, `box` (and `gen` for input), whose readers and
  writers snip has not ported yet.

## Decision

- `FormatCatalogue/RecordReaderCatalogue.Create(name, InputFormatSettings)` and
  `RecordWriterCatalogue.Create(name, OutputFormatSettings)` map each ported name to its reader or
  writer, matched ordinally. The settings records hold every per-format options record
  (`CsvReaderOptions`, `TsvInputOptions`, `TableReaderOptions`, `JsonWriterOptions`, ...) and the
  `JsonListInput` the JSON reader and writer share; each reader or writer reads only its own.
- An unknown name throws `MillerFormatException` with mlr's measured message. A name mlr knows
  but snip has not ported throws `FormatNotYetPortedException`, so the command can answer through
  `NotYetPorted.Report` rather than claim mlr's error.
- `Snip.Miller.Formats` does not reference `Snip.Miller.Options`: turning `MillerReaderOptions`
  and `MillerWriterOptions` into the settings records is the command hub's wiring. The test project
  references `Snip.Miller.Options` so each shorthand flag is pinned end to end, flag to name to
  reader and writer, against mlr's measured output.
- Each name table holds at most four lambdas, as `Snip.Miller.Options` does, so no method passes the
  complexity gate's limit through cached-delegate branches.
