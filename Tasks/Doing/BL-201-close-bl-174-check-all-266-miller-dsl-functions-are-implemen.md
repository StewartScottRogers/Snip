---
id: BL-201
title: Close BL-174: check all 266 Miller DSL functions are implemented and the library passes every gate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-201 — Close BL-174: check all 266 Miller DSL functions are implemented and the library passes every gate

## Goal

Every one of the 266 functions mlr 6.24.0 lists is implemented in Snip.Miller.Dsl.Functions (none answers through the not-yet-ported path) and the whole library passes every quality gate - the remainder of BL-174.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). BL-174 was split by function class into BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200. This task fills any gap they left, removes the not-yet-ported path if nothing uses it, and runs the whole library's gates once.

## Acceptance criteria

- [ ] Every function in mlr help list-functions (6.24.0) is in the name table with Miller's arity and has an implementation, pinned by a unit test over all 266 names, and an unknown name gives mlr: function name not found: <name>.
- [ ] Each function class has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [ ] Time-zone-dependent results are pinned per platform or measured on Linux, so the tests pass on Windows, Linux and macOS.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd42b12b f300f932 ad07ef2d 73618814.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd42b12b f300f932 ad07ef2d 73618814.
