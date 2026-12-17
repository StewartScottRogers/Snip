---
id: BL-196
title: Port Miller's stats DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-196 — Port Miller's stats DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's stats functions, each giving mlr 6.24.0's answer: antimode count distinct_count kurtosis maxlen mean meaneb median minlen mode null_count percentile percentiles skewness sort_collection sparkline stddev sum sum2 sum3 sum4 variance.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Over maps and arrays: count, sum, mean, median, percentile(s) with Miller's options map (interpolate, output_array_not_map, array_is_final_sorted), mode, antimode, variance, stddev, meaneb, skewness, kurtosis, minlen, maxlen, sort_collection, distinct_count, null_count.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Stats.

## Notes

- Ported from mlr v6.24.0 pkg/bifs/stats.go, percentiles.go and sparkline.go plus pkg/mlrval/mlrval_cmp.go (collation), all BSD-2. Every expected value in Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats was measured with mlr -n put 'end{print ...}' on the pinned mlr.exe.
- Files: Stats/CountingFunctions (count null_count distinct_count mode antimode), MomentFunctions (sum sum2 sum3 sum4 mean variance stddev meaneb skewness kurtosis), ShapeFunctions (minlen maxlen sort_collection sparkline), PercentileFunctions + PercentileOptions (median percentile percentiles), with shared StatsCollection (collection check, Miller arithmetic, Go float-to-int), MillerElementText (Miller's original/JSON text) and MillerCollation.
- Decision (ADR-0108): the stats functions call the Arithmetic class's own + - * / through a private registry; where Go panics (variance of a non-numeric element, interpolated percentile past the array or NaN, median/percentile with oa:true) snip gives (error), as ADR-0098 did.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 0 failing members after splitting four methods for complexity; 100% line and branch coverage. dotnet build clean; fast tests green (0 failures). Changes are platform-neutral (no file system, paths or processes), which covers CI on Linux and macOS.
- --ai-help unchanged: it does not list individual Miller DSL functions, and no new option or subcommand was added.
## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f e60417b2.
- 2026-12-17: Doing -> Done. All 22 Miller stats DSL functions answer as mlr 6.24.0 through the function registry
