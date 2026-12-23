# ADR-0262: Miller's counting verbs sort through the DSL's sort, and exit 2 where mlr panics on a record

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-634)

## Licence, recorded with the port that uses it (ADR-0003)

mlr's `surv` calls `github.com/kshedden/statmodel` (v0.0.0-20210519035403-ee97d3e48df1 in Miller's `go.mod`). Its `LICENSE` is BSD-3-Clause,
"Copyright ©2018 Kerby Shedden", and was read before the source. It permits a translation that keeps the notice, which is in
`THIRD-PARTY-NOTICES.txt`.

## Context

- `most-frequent`, `least-frequent` and `rank` sort with Go's `sort.Slice`, which is not stable. With 30 values of three
  different counts, mlr 6.24.0 does not give equal counts in input order. `GoSliceSorter` ports that sort, but it is internal to
  `Snip.Miller.Dsl.Functions`, which a verb library does not reference (ADR-0233).
- `rank` orders values of every type: numbers, booleans, text, arrays, maps, null. The DSL's `<` and `<=>` compare a
  number with text as text, so they give another order. The DSL's `sort` gives the right one.
- `fraction` panics in mlr, exit 2, when a field's first number is not in its group's first record (`x=` then `x=1`; or `x=1` then
  `y=2` with `-f x,y`). `fraction` and `rank` also panic when told to work on the field they add (`rank -f x,x_rank`).
  `VerbStoppedException` could only exit 1.

## Decision

- **Verbs reach Go's sort through the DSL's `sort`**, found with `VerbSurroundings.FindFunction`. The frequency verbs sort a map from
  grouping key to count with flags `nrv` and `nv`, whose comparisons are the ones mlr's verbs make. `rank` sorts an array, and
  asks `<` about two numbers and `sort` about any other pair. No second port of the sort, and no change to the verb contract.
- **`VerbStoppedException` gets an exit code**, 1 unless it is made by `Panic` or `NilPointerPanic`, which give 2 and the first line of Go's
  message without the goroutine trace, as ADR-0124 does for flags. `MillerStopException` carries it to the run.
- **The panics of `fraction` and `rank` are reproduced**, since a script sees mlr's exit code (ADR-0002).

## Consequences

- `snip data fraction` fails on data where a kinder program would answer, exactly where mlr does.
- A panic cannot be a differential test, because the trace differs on every run; unit tests pin its first line and exit code.
- `rank` inherits the DSL sort's known difference: text past U+FFFF sorts by UTF-16 unit (ADR-0103).
