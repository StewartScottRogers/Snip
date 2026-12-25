# ADR-0428 — snip data stops where a map or array with an absent value needs a text

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-720)

## Context

A record can hold an absent value: `$c=[$a,$nosuch]`, or `stats1 -i -a p50` of two maps. Measured with the pinned mlr 6.24.0:

- An absent that is a field, or an element that auto-flatten made a field, is written `(absent)` in every format but YAML (`null`) and JSON.
  Verbs group, count and compare it by that text.
- JSON has no text for one. The JSON writer stops at the record, before its comma, with
  `mlr: internal coding error: absent-values should not have been assigned` and `mlr: exiting due to data error`, exit 1. What came before is
  kept and the list is not ended. By then every verb has had the rest of the batch.
- Where anything else needs the text of a map or array that holds one (`sort -f`, `count-distinct`, `string`, a format without nesting under
  `--no-auto-flatten`), mlr ends its program there: the first line only, exit 1, standard output not yet written lost.
- `json-stringify` gives `(error)`. `uniq -a` takes every record with an absent for the same one.
- When `tee` writes the same record, the end differs from run to run. In 12 runs of `--ojson put ... then tee f1`, standard output was that of
  the JSON writer's stop each time, and `f1` empty. With `--oxtab` and `tee --ojson`, and with a JSON redirect of `put`, mlr ended in Go's
  deadlock panic, exit 2, 12 times out of 12.

## Decision

- `MillerValueString` throws `MillerAbsentTextException` for such a map or array, whichever verb or function asks. The run ends there and
  loses the batch in flight. After a `tee` or `split` the exception is held back, as any other failure is (ADR-0255).
- **A record that the writer cannot take is treated as the data error of `-x` is (ADR-0374)**, for CSV's schema change too: the verbs have the
  rest of the batch, and the writer takes nothing more.
- When `tee` or `split` fails as well, the writer's failure is the one reported, and the list stays open.
- The deadlock is not copied: the failure is reported with exit 1.

## Consequences

- No JSON output of `snip data` has a gap where a value should be, and the exit code says when a record was not written.
- Functions that give `(error)` for such a map without needing its text still do; `KnownDifferences.txt` lists them.
