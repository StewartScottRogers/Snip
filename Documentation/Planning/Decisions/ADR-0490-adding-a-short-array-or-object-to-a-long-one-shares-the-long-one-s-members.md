# ADR-0490: Adding a short jq array or object to a long one shares the long one's members

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-979)
- Amends ADR-0478 (which covered setting one element or key)

## Context

`+` on arrays and objects copied both sides, and `*` on objects copied the left one, so
`reduce range($n) as $i ([]; . + [$i])`, the same with objects, and `add` over many arrays or objects
took time growing with the square of the length. jq changes the left side in place.

## Decision

`JqArray.Concat` and `JqObject.WithMembersOf` give the joined value. When the left side has 32 elements
or keys or more and the right side has at most an eighth as many, the result shares the left side's
members, as `With` does (ADR-0478). Otherwise it is a flat copy: a right side that long costs as much
to add as copying both, and a flat array is faster to read. Elements are added one at a time, because
`ImmutableList.AddRange` with one element at a time took several times as long when measured.

## Consequences

Building an array or object by adding to it takes `n log n` time, and neither side ever changes.
The first addition to a long flat value copies it once, so adding many times to the same flat value
converts it each time. Adding to the front (`[$x] + .`) still copies the long side, as jq does.
