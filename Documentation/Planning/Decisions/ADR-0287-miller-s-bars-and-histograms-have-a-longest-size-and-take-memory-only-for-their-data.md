# ADR-0287: Miller's bars and histograms have a longest size, and take memory only for their data

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-635)

## Context

Two flags of the text chart verbs size mlr 6.24.0's memory by their number alone:

- `bar -w n` draws all `n + 1` bars before it reads a record, so it takes memory with the square of `n`. `-w 10000` took 234 MB
  for one record. `-w 40000` and `-w 2000000000` were stopped after 20 s without an answer.
- `histogram --nbins n` makes a count for every bin of every field and holds a record for every bin. `--nbins 1000000` had
  reached 627 MB and `--nbins 4000000` 2 GB when they were stopped after 20 s, on a busy machine.

mlr panics, exit 2, on `-w` of 0 or less (for -1 only once a record has a number), on either flag near the largest int, and in
`histogram` where a value's bin is not there: a value just under `--hi` whose bin rounds up to `--nbins`, or minus infinity with
`--auto`.

## Decision

- **A bar is drawn when its record goes on**, and `histogram` holds counts only for bins that counted a value and makes one
  record at a time. The output is mlr's.
- **A bar has at most 1,048,576 characters, and a histogram at most 1,048,576 bins.** More ends the run before a record is read:
  exit 1, with a message that starts `mlr bar:` or `mlr histogram:`. This also answers where mlr panics because the number is too large.
- **The other panics are reproduced**: the first line of Go's message, without the goroutine trace, and exit 2 (ADR-0124, ADR-0262).
- **`sparkline` and `histogram -s` draw with the DSL's `sparkline`, and `bar --auto` writes its limits with `fmtnum` and `%g`**,
  through `VerbSurroundings.FindFunction`, so a verb and its function cannot differ.

## Consequences

- `snip data` refuses a histogram of more than 1,048,576 bins that mlr would make given enough memory and time, and so a bar whose
  `-c`, `-x` or `-b` text is tens of thousands of characters long.
- A verb or format that holds records, such as `tac` or PPRINT, still holds every bar or bin, up to those limits.
