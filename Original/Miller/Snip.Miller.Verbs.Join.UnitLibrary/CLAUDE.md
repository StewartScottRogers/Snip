# Snip.Miller.Verbs.Join.UnitLibrary

join and its unpaired-record modes. Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What it holds

- `JoinVerb`: `Parse` reads join's flags from the command line (`JoinParse`: parsed, failed with
  mlr's whole message, or help asked for, which prints `JoinUsage.Text` and exits 0), and
  `CreateTransformer` makes the `IRecordTransformer`: `UnsortedJoinTransformer` by default,
  `SortedJoinTransformer` (with `JoinBucketKeeper`) for `-s`. Translated from mlr 6.24.0's
  `pkg/transformers/join.go` and `utils/join_bucket*.go` (BSD-2-Clause).
- References only `Snip.Miller.Records` (ADR-0075). Two seams stand in for the rest of Miller:
  `IJoinLeftFileFormat` is the main flag table, for the left-file input flags given after
  `join` (`-i csv`, `--ifs ;`, ...; join takes any main flag, as mlr does), and
  `IJoinLeftRecordSource` reads the left file lazily with those flags on top of the main options.
- `--prepipe` and `--prepipex` are accepted and never run: mlr 6.24.0 does the same (its
  left-file reader has the prepipe commented out; measured with `--prepipe nosuchcmd`).
- Join fields group and compare by their text (`MillerValueString.KeyOf`, Miller's `String()`): values
  joined by commas for the unsorted join's key, UTF-8 byte order for `-s`. Every expectation in
  the tests is measured from the pinned mlr 6.24.0.
- An unpaired left record is emitted with its place in the left file, `FILENUM` always 2 (`LeftRecord`, ADR-0240). Held
  left records keep only their number and their shared header; the context is made as they come out.
