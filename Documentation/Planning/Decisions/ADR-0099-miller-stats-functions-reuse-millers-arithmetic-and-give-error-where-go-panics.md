# ADR-0099: Miller's stats functions reuse Miller's arithmetic and give (error) where Go panics

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-196)

## Context

Miller 6.24.0's Stats function class (`antimode count distinct_count kurtosis maxlen mean meaneb
median minlen mode null_count percentile percentiles skewness sort_collection sparkline stddev sum
sum2 sum3 sum4 variance`, `pkg/bifs/stats.go`, `percentiles.go`, `sparkline.go`) works over an
array or a map. Measured on the pinned mlr with `mlr -n put 'end{print ...}'`:

- An absent argument gives absent; any other non-collection gives `(error)`.
- Sums fold Miller's own `+` and `*` from int 0, so `sum([1,""])` is 1, an int overflow turns float,
  and a string or boolean element gives `(error)`; `mean` divides with Miller's `/` (`mean([1,2,3])`
  is the int 2).
- `distinct_count`, `mode`, `antimode`, `minlen` and `maxlen` group or measure values by their
  original text; a nested array or map counts as its multi-line JSON text (`maxlen([{"a":1}])` is 12).
- `sort_collection` orders numbers, then booleans, then empty and strings by bytes, then arrays,
  maps, errors and absent (`mlrval.LessThan`).
- Go panics in four places: `variance`, `stddev` or `meaneb` of a non-numeric element (`Internal
  coding error detected at file stats.go line 30`); an interpolated percentile whose index lands past
  the array or overflows (`percentile([1,2,3],250,{"il":true})`, `1e300`, NaN); and `median` or
  `percentile` with `{"oa":true}` (`mlrval_get.go line 163`).
- A non-interpolated percentile index is Go's `int(p*n/100)`; on amd64 an out-of-range float
  converts to the smallest int, so `percentile([1,2,3],1e300)` clamps to the first element, 1.

## Decision

- The stats functions call the Arithmetic class's own `+`, `-`, `*` and `/` (a private registry
  of `ArithmeticFunctionRegistrar`), so every type rule and int overflow matches without a copy.
- Element text is `MillerElementText`: a scalar's output text, a collection as Miller's JSON (an
  array of scalars on one line, anything else one element per line, two spaces a level).
- Go's float-to-int conversion is reproduced (`StatsCollection.ToGoInt`): NaN and out-of-range give
  `long.MinValue`.
- Where Go panics, snip gives `(error)`, as ADR-0098 decided for the System class: the panic is an
  internal-coding-error trap, not designed behaviour, and the function contract has no fatal path.
- `sort_collection` sorts stably. Go's `sort.Slice` is stable only below 13 elements; values it
  ranks equal (two arrays, 1 and 1.0) may come out in another order beyond that.

## Consequences

- A differential case that makes mlr panic differs in exit code and output; such a case is
  recorded in `KnownDifferences.txt` if one is ever added.
