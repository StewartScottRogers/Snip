---
id: BL-174
title: Port Miller's DSL built-in functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-174 — Port Miller's DSL built-in functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements the 266 built-in functions mlr 6.24.0 lists (mlr help list-functions), each giving the pinned binary's answer.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate pkg/bifs. One file per function class (arithmetic, bit, boolean, collections, conversion, hashing, higher-order, math, stats, string, system, time, typing) and a name table the evaluator looks up, with Miller's arity checks. Reference Snip.Miller.Records for values (one project reference). Hashing uses System.Security.Cryptography (crc32 by hand). Time functions: strftime and strptime with Miller's format letters, by hand; time-zone functions take TZ through an injected lookup and need IANA zones, and the pinned Windows binary has no zone database (Miller.md, Environment variables), so measure those on Linux or pin them per platform. system, exec and os functions run through an injected seam. Higher-order functions (apply, select, reduce, fold, sort with a function) take a callback delegate so this library does not reference the evaluator. If the run is short of time, split by function class with the board script rather than leave a class out.

## Acceptance criteria

- [x] The work was done elsewhere: BL-188 to BL-201, all in `Done`.

## Notes

- 2026-12-17 (lane 2): Sized before any code. The pinned mlr 6.24.0 lists 266 functions in 12 classes (arithmetic 24, boolean 16, collections 18, conversion 17, hashing 4, higher-order 7, math 38, stats 22, string 35, system 7, time 36, typing 42; there is no separate bit class and no crc32). That is far beyond one run at 100% coverage with measured expectations, so, as Context allows, it is split by function class: BL-188 (contract, 266-name table with arity, error messages, seams, one registrar file per class folder), BL-189 arithmetic, BL-190 boolean, BL-191 collections, BL-192 conversion, BL-193 hashing and system, BL-194 higher-order, BL-195 math, BL-196 stats, BL-197 string, BL-198 typing, BL-199 UTC and duration time, BL-200 local-time and time-zone, and BL-201 the remainder (all 266 implemented, the whole library's gates, BL-174's criteria). Class tasks touch only their own folders so they run in parallel after BL-188. Measured: unknown name gives `mlr: function name not found: nosuch` (exit 1); wrong count gives `mlr: function strlen invoked with 2 arguments; expected 1`; the Windows binary answers `(error)` to `strftime_local(0,"%Y","Asia/Tokyo")` (no zone database). BL-175 and BL-176 now depend on the new IDs instead of BL-174.

- 2026-12-17 (lane 2): Renumbered on rebase: another lane had taken BL-179..BL-187 for BL-168's split, so this split is BL-188..BL-201 (BL-188 contract, BL-189..BL-200 classes, BL-201 remainder).

Closed by BL-928 as already done elsewhere: BL-188 to BL-201.

The criteria before that, none of them ticked:

- Every function in mlr help list-functions (6.24.0) is in the name table with Miller's arity, and an unknown name gives mlr: function name not found: <name>.
- Each function class has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- Time-zone-dependent results are pinned per platform or measured on Linux, as Context says, so the tests pass on Windows, Linux and macOS.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7278b954 f300f932 e61db092 73618814.
- 2026-12-17: Doing -> Deferred. Split into BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200, BL-201
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6eaf4df9.
- 2026-12-24: Doing -> Done. No open work: done by BL-188 to BL-201 (ADR-0395, BL-928).
