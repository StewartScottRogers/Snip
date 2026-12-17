---
id: BL-200
title: Port Miller's local-time and time-zone DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188, BL-199]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time]
requirement: none
created: 2026-12-17
completed:
---
# BL-200 — Port Miller's local-time and time-zone DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's time-zone functions, each giving mlr 6.24.0's answer: gmt2localtime localtime2gmt localtime2nsec localtime2sec nsec2localdate nsec2localtime sec2localdate sec2localtime strfntime_local strftime_local strpntime_local strptime_local.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Time-zone functions take TZ (the argument, else the TZ value in the function context) through the injected time-zone lookup and need IANA zones. The pinned Windows binary has no zone database: it answers (error) to strftime_local(0,"%Y","Asia/Tokyo") (measured for BL-174), so measure the zone answers with the pinned mlr 6.24.0 on Linux (the CI image or a container) or pin each platform's answer in its own test with OSCondition. Tests use a fake zone lookup with fixed offsets where they can, so they pass on Windows, Linux and macOS. Reuses the strftime/strptime engine from BL-199.

## Acceptance criteria

- [ ] Every function this task names is registered and callable through the name table with Miller's arity.
- [ ] Each function has unit tests whose expected values were measured with the pinned binary, including absent and empty inputs, unknown zones and type errors ((error)).
- [ ] Time-zone-dependent results are pinned per platform or measured on Linux, so the tests pass on Windows, Linux and macOS.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Time/.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f c9eaea65 ad07ef2d 83f679eb.
