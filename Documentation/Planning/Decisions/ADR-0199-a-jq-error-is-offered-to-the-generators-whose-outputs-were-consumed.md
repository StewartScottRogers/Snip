# ADR-0199: a jq error is offered to the generators whose outputs were consumed

- Status: Accepted; amended by ADR-0412 (a consumer names its sources, and the driver stack offers them the error)
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-273)

## Context

In jq-1.8.2 a `?//` alternative is a fork point (`DESTRUCTURE_ALT` in src/execute.c, MIT) that catches any
error raised while it is on the fork stack, wherever it was raised: `[1] | (. as [$a] ?// $a | $a) |
if . == 1 then error("x") else . end` gives `[1]`. `try` and `label` do not catch an error raised
downstream of their outputs. The driver of ADR-0143 offered an error only to the generators that had
pushed the one that raised it, so a `?//` never saw an error from a consumer of its output.

## Decision

1. **`JqGenerator.Recover(error, isDownstream)`** says whether a generator goes on after an error.
   `isDownstream` is true when whatever consumed one of its outputs raised the error. `try` and `label`
   recover only when it is false; a `?//` alternative recovers in both cases.
2. **A consumer passes the error to its sources.** A generator that runs a source on a driver of its own
   (`JqFlatMap`, `JqMappedOutputs`, `JqCombinationOutputs`) offers it any error it raised, pushed or was
   offered, with `JqDriver.RecoverDownstream`, the newest source first, as jq unwinds its fork stack.
3. **Nodes that run filters are built from those generators, not C# iterators**, which cannot resume after
   an error: object construction, `and`, `or`, `//`, `reduce`, `foreach`, `range`, `getpath`, destructuring
   and the assignments, in both modes.
4. **`reduce`, `foreach` and `|=` take the state**, as jq's `LOADVN` does: it is `null` until the update gives
   an output. This shows after a recovered error, and in `foreach` after an update with no output
   (`[foreach (1, 2) as $x (0; if $x == 1 then empty else [., $x] end)]` is `[[null,2]]`).
5. **`break` is an error here too**, so `first(. as [$a] ?// $a | $a)` on `[1]` gives `1` and `[1]`, and an update
   `. |= (. as [$a] ?// $a | $a)` fails with `Paths must be specified as an array`, both as jq-1.8.2 does.

## Consequences

A new node or intrinsic that enumerates a filter's outputs lazily in a C# iterator hides any `?//` in that
filter from later errors: use the generators. One that runs a filter to its end first (`[f]`, `last(f)`)
is not affected.
