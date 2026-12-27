# ADR-0478: A changed jq array or object shares what did not change with the one it came from

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation

## Context

`snip json` copied a whole array or object to set one element of it, so `.[] |= f`, `.[] += 1`,
`map_values(f)` and `reduce ... (.; .[$i] = ...)` took time growing with the square of the length
(BL-949). jq changes a value in place when nothing else refers to it, which it knows from reference
counts. .NET has none, and a program can still refer to a value through a variable, a later output,
a `?//`, `try` or a `reduce` state.

## Decision

`JqArray` and `JqObject` stay unchangeable. `JqArray.With` and `JqObject.With` give the changed one:
below 32 elements or keys a flat copy, from 32 on an `ImmutableList` (and, for an object's members,
an `ImmutableDictionary`), which the next change shares. Both are part of .NET itself: no package.

Changing in place where only one owner was proved was rejected: it needs every path that can hand a
value to the program to be tracked, and one missed path gives a wrong result.

## Consequences

Setting every member takes `n log n` time and no value ever changes. The first change of a long
array read from input copies it once. Reading a changed long array by position takes `log n` steps
rather than one. An update is still several times slower than jq's in-place one.
