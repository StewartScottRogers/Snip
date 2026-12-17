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
completed:
---
# BL-174 — Port Miller's DSL built-in functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements the 266 built-in functions mlr 6.24.0 lists (mlr help list-functions), each giving the pinned binary's answer.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate pkg/bifs. One file per function class (arithmetic, bit, boolean, collections, conversion, hashing, higher-order, math, stats, string, system, time, typing) and a name table the evaluator looks up, with Miller's arity checks. Reference Snip.Miller.Records for values (one project reference). Hashing uses System.Security.Cryptography (crc32 by hand). Time functions: strftime and strptime with Miller's format letters, by hand; time-zone functions take TZ through an injected lookup and need IANA zones, and the pinned Windows binary has no zone database (Miller.md, Environment variables), so measure those on Linux or pin them per platform. system, exec and os functions run through an injected seam. Higher-order functions (apply, select, reduce, fold, sort with a function) take a callback delegate so this library does not reference the evaluator. If the run is short of time, split by function class with the board script rather than leave a class out.

## Acceptance criteria

- [ ] Every function in mlr help list-functions (6.24.0) is in the name table with Miller's arity, and an unknown name gives mlr: function name not found: <name>.
- [ ] Each function class has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [ ] Time-zone-dependent results are pinned per platform or measured on Linux, as Context says, so the tests pass on Windows, Linux and macOS.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7278b954 f300f932 e61db092 73618814.
