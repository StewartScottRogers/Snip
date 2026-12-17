---
id: BL-191
title: Port Miller's collections DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Collections, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValueKind.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-191 — Port Miller's collections DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's collections functions, each giving mlr 6.24.0's answer: append arrayify concat depth flatten get_keys get_values haskey hasvalue json_parse json_stringify leafcount length mapdiff mapexcept mapselect mapsum unflatten.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Maps and arrays: Miller's 1-up and negative indexing, out-of-bounds errors, json_decode/json_encode with Miller's JSON formatting (multi-line and single-line).

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Collections.

## Notes

- Translated from Miller v6.24.0 `pkg/bifs/collections.go`, `pkg/mlrval/mlrval_json.go`, `mlrmap_json.go`,
  `mlrmap_flatten_unflatten.go` and `mlrval_cmp.go` (BSD-2-Clause), then measured every case with the pinned
  mlr 6.24.0 (`mlr -n put 'end{print ...}'`). Notable measured rules: `hasvalue` uses `mlrval.Equals`, under
  which any two arrays (or maps, errors, nulls) are equal and "1" never equals 1; `json_parse` reads the first
  JSON value and ignores the rest ("0x1F" gives 0); `json_stringify` writes ints by value and floats by their
  text when it is a JSON number; `length(error)` is 0 while `depth`/`leafcount(error)` are error.
- Decisions (ADR-0097): the JSON codec lives in Collections/ (no reference to Snip.Miller.Formats, so no wait
  on BL-183); JSON null needed a new `MillerValueKind.Null`/`MillerValue.Null`, so touches were widened to
  `MillerValue.cs`, `MillerValueKind.cs` and `MillerValueTests.cs` in Snip.Miller.Records, which no task in
  Doing on origin/work/dark-factory names; `depth` of a collection holding an error gives error where mlr
  stops with an internal coding error.
- Follow-up filed: BL-244 (standard-error seam for unflatten's empty-piece warning).
- Tests drive each function through `MillerFunctionRegistrars.CreateRegistry()`; Snip.Miller.Dsl.Functions
  and Snip.Miller.Records both measure 100% line and branch, 0 failing members. The functions are pure (no
  file system, path or process), so the tests are platform-neutral. `snip data` is not wired yet (BL-176), so
  `--ai-help` does not change.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f 0352bd34.
- 2026-12-17: Doing -> Done. Miller's 18 collections DSL functions, with JSON encode/decode and JSON null, match mlr 6.24.0
