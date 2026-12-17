---
id: BL-198
title: Port Miller's typing DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Typing, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Typing]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-198 — Port Miller's typing DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's typing functions, each giving mlr 6.24.0's answer: asserting_absent asserting_array asserting_bool asserting_boolean asserting_bytes asserting_empty asserting_empty_map asserting_error asserting_float asserting_int asserting_map asserting_nonempty_map asserting_not_array asserting_not_empty asserting_not_map asserting_not_null asserting_null asserting_numeric asserting_present asserting_string is_absent is_array is_bool is_boolean is_bytes is_empty is_empty_map is_error is_float is_int is_map is_nan is_nonempty_map is_not_array is_not_empty is_not_map is_not_null is_null is_numeric is_present is_string typeof.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. is_* predicates and asserting_* functions; an asserting_* failure gives mlr: is_int type-assertion failed at NR=... FNR=... FILENAME=... (Miller.md, Errors) - the NR/FNR/FILENAME come through the function context. typeof and asserting_null etc. over absent, empty, error, map, array, funct.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Typing.

## Notes

- All 42 typing functions measured on mlr 6.24.0 (mlr -n put -f prog.mlr, end{print ...}) over absent (@y), empty, string, int, float, NaN (0/0), boolean, empty/non-empty map and array, error (strptime("x","y")) and a function literal; the tests in Snip.Miller.Dsl.Functions.UnitTests/Typing pin those answers.
- A failed asserting_* throws MillerTypeAssertionException; the evaluator adds NR/FNR/FILENAME through DescribeFailure (ADR-0101), since MillerFunctionContext holds no record position. Measured: asserting_nonempty_map reports is_non_empty_map; there is no asserting_nan.
- is_bytes is always false (no measured expression gives bytes; MillerValueKind has none). asserting_present on a function literal returns the absent slot, where Miller returns the function (ADR-0101).
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 0 failing members. dotnet build clean, fast tests green. Platform-neutral: no paths, file system or processes.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f 999095a3.
- 2026-12-17: Doing -> Done. Miller's 42 typing functions (is_*, asserting_*, typeof) answer as mlr 6.24.0 does
