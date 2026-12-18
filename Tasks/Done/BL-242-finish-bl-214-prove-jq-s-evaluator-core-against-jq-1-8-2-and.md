---
id: BL-242
title: Finish BL-214: prove jq's evaluator core against jq-1.8.2 and pass the quality gates
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary, Original/Jq/Snip.Jq.Evaluator.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-242 — Finish BL-214: prove jq's evaluator core against jq-1.8.2 and pass the quality gates

## Goal

Everything BL-214 asked for holds together: Snip.Jq.Evaluator runs a parsed jq program as a generator over values with paths, assignment, reduce, foreach, try/catch, label/break, closures, $ENV, $__loc__, input/inputs and the builtin catalogue, and the library passes every quality gate.

## Context

The last part of BL-214, after BL-243 (engine and catalogue), BL-239 (paths and assignment), BL-240 (core C builtins) and BL-241 (builtin.jq). Check BL-214's acceptance criteria one by one against the merged library, add any missing measured unit test, and bring Snip.Jq.Evaluator.UnitLibrary to 100% line and branch coverage, complexity at most 10 and CRAP at most 30. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [x] Each construct and core builtin BL-214 names has a unit test against values measured from jq-1.8.2.
- [x] The builtin catalogue interface lets a library register a function, shown by a unit test.
- [x] The `foo/0 is not defined` compile error renders as Jq.md measures, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- Criteria checked one by one against the merged library (BL-243, BL-239, BL-240, BL-241). Every construct BL-214 names (paths, assignment, reduce, foreach, try/catch, label/break, closures, `$ENV`, `$__loc__`, input/inputs) and every core builtin it lists (length, keys, type, error, empty, not, path, getpath, has, in, input, debug, stderr, input_filename, halt, halt_error, env, builtins) already had measured unit tests; none was missing. To prove the pinned values, a throwaway PowerShell script ran each of the test project's 689 string `DataRow`s through the pinned jq-1.8.2 binary (`jq -c PROGRAM` on the row's input): 662 matched byte for byte. The other 27 are rows the script cannot replay as `jq -c PROGRAM INPUT` (`-n` with inputs, compile-error stderr, halt_error stderr, direct `JqPathEditing`/`JqValueSetting` calls): replayed by hand as `jq -n` inputs, `halt_error`, `delpaths`/`getpath` programs, all matched; the three `JqValueSetting` rows are jv_set branches no program reaches, worded as jq-1.8.2 words `[1,2] | .[[1]] = 5` (measured).
- Catalogue registration: `Catalogue/JqBuiltinCatalogueTests` (`ARegisteredBuiltinIsCalledFromAProgram`). Compile error: `Engine/JqCompilerTests.UndefinedNamesRenderAsJqMeasures` (LF and CR LF), the same bytes as jq-1.8.2 and Jq.md.
- Fixed `dotnet format --verify-no-changes`: import ordering in six `Core/` files (JqExplodeBuiltin, JqNegateBuiltin, JqNotBuiltin, JqToJsonBuiltin, JqToStringBuiltin, JqTypeBuiltin).
- Gates: Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary gives 100% line, 100% branch, 628 members, 0 failing, worst CRAP 10. 766 evaluator tests green.
- Stack depth, measured (Windows, secondary thread, default stack): `repeat` works at 3000 steps and overflows at 10000; `range/3`, `until` and a self-call in tail position work at 1000 and overflow at 3000. jq-1.8.2 runs all of them at 1000000 in under 3 s. `reduce` and `range/2` are iterative and fine at 1e6. Out of scope here: the fix is a change of evaluation model across Engine/ and Paths/ (jq's heap fork stack and tail calls), not a proof of the existing core. Filed as BL-300 (model: opus) with the measurements, and recorded in the project CLAUDE.md.
- For BL-221 (host): jq-1.8.2 gives `"<stdin>"` for `input_filename` on standard input (measured), `null` under `-n` before any input, and the file name for a file; the host's `IJqProcessHost.CurrentFileName` should give those.
- BL-273's `?//` and `.a.b?` differences were not needed by these criteria and are left there.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 86ae1bf6 636e2256 5d24f5da 820b28fd.
- 2026-12-18: Doing -> Done. Snip.Jq.Evaluator's measured tests replayed against jq-1.8.2 (662/689 rows byte-identical, the rest by hand), format clean, every quality gate passes
