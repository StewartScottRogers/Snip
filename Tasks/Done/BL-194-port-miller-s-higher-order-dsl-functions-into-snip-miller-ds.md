---
id: BL-194
title: Port Miller's higher-order DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/HigherOrder]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-194 — Port Miller's higher-order DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's higher-order functions, each giving mlr 6.24.0's answer: any apply every fold reduce select sort.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. apply, select, reduce, fold, sort, any, every call the injected callback delegate; sort also takes Miller's flag strings (f, c, n, t, r and combinations).

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under HigherOrder.

## Notes

- Ported from Miller v6.24.0 `pkg/dsl/cst/hofs.go` and `pkg/mlrval/mlrval_cmp.go`; every expected value in `Snip.Miller.Dsl.Functions.UnitTests/HigherOrder` was measured with `mlr -n put 'end{print ...}'` on the pinned mlr.exe (about 90 expressions, incl. empty/absent/non-collection inputs giving `(error)` and every fatal message).
- Decisions in ADR-0097: Go 1.24 `sort.Slice` (pdqsort) ported step for step in `GoSliceSorter` because sort is unstable in mlr (a 70-element case-folded sort pins the tie order); facette/natsort ported as `NaturalStringOrder`; fatal mlr errors (exit 1) are `HigherOrderFunctionException`, whose `DescribeFor(name)` adds the function literal name to sort's comparator message.
- Left for the evaluator (BL-175): catch `HigherOrderFunctionException` and print it with exit 1, pass the literal's name to `DescribeFor`, and make Miller's arity check ("argument function ... has arity 2; needed 1 for array"), since only the evaluator knows a literal's arity and name.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 0 failing members. dotnet build clean; fast tests green (816 in this project). Tests are platform-neutral (no paths, files or processes), so CI on Linux and macOS is covered by keeping the change platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f cd682f1c.
- 2026-12-17: Doing -> Done. Miller's any, apply, every, fold, reduce, select and sort work in Snip.Miller.Dsl.Functions, matching mlr 6.24.0
