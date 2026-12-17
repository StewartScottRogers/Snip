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
completed: 2026-12-17
---
# BL-200 — Port Miller's local-time and time-zone DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's time-zone functions, each giving mlr 6.24.0's answer: gmt2localtime localtime2gmt localtime2nsec localtime2sec nsec2localdate nsec2localtime sec2localdate sec2localtime strfntime_local strftime_local strpntime_local strptime_local.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Time-zone functions take TZ (the argument, else the TZ value in the function context) through the injected time-zone lookup and need IANA zones. The pinned Windows binary has no zone database: it answers (error) to strftime_local(0,"%Y","Asia/Tokyo") (measured for BL-174), so measure the zone answers with the pinned mlr 6.24.0 on Linux (the CI image or a container) or pin each platform's answer in its own test with OSCondition. Tests use a fake zone lookup with fixed offsets where they can, so they pass on Windows, Linux and macOS. Reuses the strftime/strptime engine from BL-199.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with the pinned binary, including absent and empty inputs, unknown zones and type errors ((error)).
- [x] Time-zone-dependent results are pinned per platform or measured on Linux, so the tests pass on Windows, Linux and macOS.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Time/.

## Notes

- Measured with the pinned mlr 6.24.0 Linux release (miller-6.24.0-linux-amd64 from the v6.24.0 GitHub release) under WSL Ubuntu, local zone America/Phoenix, TZ unset and TZ=Asia/Tokyo; the Windows binary has no zone database. Semantics translated from pkg/bifs/datetime.go, pkg/lib/time.go and pkg/pbnjay-strptime at v6.24.0 (BSD-2-Clause).
- Decisions in ADR-0110: zone-argument and TZ rules (formatting uses `TimeProvider.LocalTimeZone` when TZ is unset, parsing uses UTC), Go's `time.Date` choice for skipped and repeated wall times, and the `%Z` abbreviation fallback where TimeZoneInfo has only a long name. Exact abbreviations on every platform filed as BL-251.
- Tests use `FixedTimeZoneLookup` (custom TimeZoneInfo zones with the measured offsets and names, New York with the US rule from 2007) and a Phoenix `TimeProvider`, so they are platform-neutral; the Linux and macOS criterion is met by that and the fast tests green here.
- Also measured and fixed: `strftime("", 3)` gives `""` (the empty instant is checked before the format), now shared by the local formatters.
- Measure-CodeQuality.ps1 for Snip.Miller.Dsl.Functions.UnitLibrary: 100% line, 100% branch, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f c9eaea65 ad07ef2d 83f679eb.
- 2026-12-17: Doing -> Done. Miller's twelve local-time and time-zone DSL functions answer as mlr 6.24.0 does
