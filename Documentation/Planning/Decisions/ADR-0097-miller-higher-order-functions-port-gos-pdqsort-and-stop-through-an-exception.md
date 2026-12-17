# ADR-0097: Miller's higher-order functions port Go's pdqsort and stop through an exception

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-194)

## Context

BL-194 ports Miller 6.24.0's higher-order functions (`any`, `apply`, `every`, `fold`, `reduce`,
`select`, `sort`) into `Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder`, translated from
Miller's `pkg/dsl/cst/hofs.go` and `pkg/mlrval/mlrval_cmp.go` (BSD-2-Clause). Every answer was
measured on the pinned mlr with `mlr -n put 'end{print ...}'`. Three things are not plain:
`sort` calls Go's `sort.Slice`, which is not stable, so equal elements end in an order only
that algorithm gives (a 70-element case-folded sort shows it); a function literal that returns
the wrong kind of value makes Miller print a message and exit 1, which no function before this
one did; and some of those messages name the function literal, which the
`MillerFunctionCallback` delegate does not carry.

## Decision

- **Sorting.** `GoSliceSorter<T>` translates Go 1.24's `pdqsort_func` (`src/sort/zsortfunc.go`,
  BSD-3-Clause, Go's own licence) step for step, xorshift pattern-breaking included, so ties
  and the calls made to a comparator literal follow mlr. `NaturalStringOrder` translates
  `github.com/facette/natsort` at the commit Miller's `go.mod` pins (BSD-3-Clause), keeping its
  answer that two equal strings each precede the other. `MillerCollation` is Miller's
  cross-type `Cmp` table. Map keys sorted numerically use `GoFloatParser`, Go's `ParseFloat`
  for decimal text, `inf`, `infinity` and `nan`.
- **Stopping.** A higher-order function that must stop Miller throws
  `HigherOrderFunctionException`, whose message is mlr's stderr line without its newline; the
  evaluator prints it and exits 1. `DescribeFor(name)` gives `sort`'s "comparator function
  ... returned non-number" line with the literal's name (`function-literal-000001` and so on),
  which only the evaluator knows.
- **Left to the evaluator.** Miller checks a function literal's arity against what the
  function passes ("argument function ... has arity 2; needed 1 for array"). The literal's
  arity and name live in the evaluator, which makes that check when it builds the callback.
- **Text.** Lexical sorts and the messages use Miller's `String()` of a value, which
  `MillerValueText` writes: `(absent)` for absent, maps and arrays as multi-line JSON with a
  two-space indent and an array of scalars on one line.
- Miller's own quirks are kept: `reduce` and `fold` over an array report an absent result
  under `apply`, `fold` over a map reports under `reduce`, `fold` over an empty map gives
  absent, and an argument of the wrong type is named `bool` for a boolean.

## Consequences

- Strings compare by UTF-16 code unit (`string.CompareOrdinal`) where Go compares UTF-8 bytes;
  the two differ only between characters U+E000-U+FFFF and characters past U+FFFF.
- `GoFloatParser` does not read Go's hex floats (`0x1p-2`) or underscores, so such a map key
  sorts as text under the numerical order.
