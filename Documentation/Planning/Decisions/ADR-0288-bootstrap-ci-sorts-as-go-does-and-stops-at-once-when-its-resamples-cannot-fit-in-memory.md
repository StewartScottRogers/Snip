# ADR-0288: bootstrap-ci sorts as Go does, and stops at once when its resamples cannot fit in memory

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-617)

## Context

- `bootstrap-ci` takes its interval from percentiles of a statistic over 1,000 resamples. A resample whose values are all equal
  has a skewness and kurtosis of NaN. Miller's comparison calls a NaN equal to every number, so where it ends depends on the
  sort: on `x=1` to `x=5` a stable sort gave other digits than mlr 6.24.0's `sort.Slice`.
- `GoSliceSorter` ports that sort (ADR-0103) but was internal to `Snip.Miller.Dsl.Functions`, which `Snip.Miller.Verbs.Stats` does
  not reference (ADR-0075). BL-662 had found the same cause in `stats1`, for equal numbers written differently.
- `-n` takes any positive 64-bit number, and mlr holds one value a resample: with a very large one it runs until memory ends.

## Decision

- **Go's sort lives in `Snip.Miller.Records`**, which every Miller part references, behind the public `GoSliceSort.Sort`. The DSL's
  `sort` and `PercentileKeeper` call it, so `stats1`, `merge-fields`, `summary` and `bootstrap-ci` place ties and NaNs as mlr does.
- **`bootstrap-ci -n` above 2,147,483,591 (.NET's longest array) stops with `fatal error: runtime: out of memory`, exit 2**, when there is a
  value to resample, before it draws. Go ends the same way, but only after filling the memory. Below that, running out of memory while
  resampling ends the same way too. With no values to resample any `-n` answers at once, as in mlr.
- **`-i -c nan` gives the first line of mlr's panic**, exit 2 (ADR-0124); without `-i`, `-c nan` answers as mlr does.
- **Every group is computed before the first record is emitted**, as in mlr, so later verbs draw what they draw there. BL-659 (mlr runs
  a chain in batches) does not reach this verb: it draws only at the end of the stream, when every batch has passed.

## Consequences

- Go's message on Windows has another wording; only the exit code can be relied on there.
- An interpolated percentile between two maps or arrays is still written as empty where mlr writes `(absent)` or, as JSON, stops.
  `stats1 -i` does the same; it has a task of its own.
