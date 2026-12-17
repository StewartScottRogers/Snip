# ADR-0104 — Miller's type assertions throw, and the evaluator adds the record location

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-198)

## Context

mlr 6.24.0's `asserting_*` functions return their argument when the matching `is_*` check holds and
otherwise write `mlr: is_int type-assertion failed at NR=2 FNR=2 FILENAME=in.csv` to standard error
and exit with status 1 (measured; in a `begin` or `end` block, or with `mlr -n`, the location is
`NR=0 FNR=0 FILENAME=(stdin)`). The check named is the `is_*` twin, except that `asserting_nonempty_map`
names `is_non_empty_map`. Snip's function contract (ADR-0084) gives a function its argument values
and a `MillerFunctionContext` of clock, system and file-system seams, which holds no record position.
A function literal reaches a function as a callback with `MillerValue.Absent` in its value slot, and
Miller's `typeof` of one is `funct`.

## Decision

- A failed assertion throws `MillerTypeAssertionException` (in `Snip.Miller.Dsl.Functions.TypingFunctions`)
  whose message is Miller's line without its location (`mlr: is_int type-assertion failed`). The
  evaluator, which knows `NR`, `FNR` and `FILENAME`, catches it, writes
  `DescribeFailure(NR, FNR, FILENAME)` and a newline to standard error, and exits 1, as it does for
  `MillerRegexParseException`. The context is not widened: only the assertions need the location,
  and the evaluator already has it.
- The `is_*` predicates judge the argument's `typeof` name, so a function literal is seen as `funct`:
  present, not empty, not null, not a map or array, and nothing else (measured).
- `is_bytes` is always false and `asserting_bytes` always fails: no Miller 6.24.0 DSL expression
  measured gives a bytes value, and `MillerValueKind` has no bytes kind.
- `asserting_present` on a function literal returns the argument slot (`absent`), since a function
  value cannot be carried as a `MillerValue`; Miller returns the function (`typeof` gives `funct`).

## Consequences

The evaluator task that wires built-in functions (BL-175) must catch `MillerTypeAssertionException`
and add the location. Everything else in the typing class matches mlr 6.24.0 as measured.
