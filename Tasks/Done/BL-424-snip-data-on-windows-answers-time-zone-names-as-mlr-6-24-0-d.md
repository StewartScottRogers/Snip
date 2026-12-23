---
id: BL-424
title: snip data on Windows answers time zone names as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerSystemTimeZones.cs, Original/Miller/Snip.Miller.UnitTests/MillerSystemTimeZonesTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerTimeZoneVariable.cs, Original/Miller/Snip.Miller.UnitTests/MillerTimeZoneVariableTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time/LocalTimeZones.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time/LocalTimestampFunctionsTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTimeZoneDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-424 — snip data on Windows answers time zone names as mlr 6.24.0 does

## Goal

snip data's named time zones give mlr 6.24.0's answers on each platform, or an ADR records why they differ.

## Context

Measured in BL-176 on Windows: mlr -n put 'end{print strftime_local(0, "%Y-%m-%d %H", "Asia/Tokyo")}' prints (error), and mlr -n --tz Asia/Tokyo with a local-time function exits 1 with 'mlr: TZ environment variable appears malformed: "Asia/Tokyo"'. The Windows mlr.exe build has no zone database. MillerSystemTimeZones uses TimeZoneInfo.TryFindSystemTimeZoneById, which finds the zone. Decide whether to match the Windows binary or the Linux one (where the zone exists), record it in an ADR, and pin it.

## Acceptance criteria

- [x] An ADR records how snip data resolves named time zones on Windows, Linux and macOS.
- [x] The two measured command lines give the decided output, pinned by unit tests.

## Notes

- `touches` widened: the second command line of the Context stops with exit 1 in mlr, and snip did not check `TZ` at all, so the check is in `MillerRun` and `MillerDslSeams`. No task in Doing names those files.
- snip's console never found `Asia/Tokyo` on Windows, because it runs without ICU; the API in an application with ICU did.
- BL-668 is about the computer's own zone in YAML and is not settled by this. BL-672 adds `ZONEINFO` and `GOROOT`.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 875b70e8 35b70c19.
- 2026-12-23: Doing -> Done. snip data finds time zones by name where mlr 6.24.0 does, and stops with mlr's error on a TZ that names none (ADR-0267)
