---
id: BL-690
title: Read time zones from ZONEINFO and GOROOT in snip data as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-660]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerSystemTimeZones.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerTimeZoneVariable.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerSystemTimeZonesTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerTimeZoneVariableTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslEnvironmentAssignable.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-690 — Read time zones from ZONEINFO and GOROOT in snip data as mlr does

## Goal

`snip data` finds `Asia/Tokyo` in the time-zone database `ZONEINFO` or a Go installation names, on Windows too, as mlr 6.24.0 does.

## Context

ADR-0267 (BL-424) measured mlr. Go looks in the folder or uncompressed zip `ZONEINFO` names, then in the system's folders (none on
Windows), then in `lib/time/zoneinfo.zip` under `GOROOT`. The files are TZif, which `TimeZoneInfo` cannot load from a path; BL-251 brings
TZif data to the time-zone seam for the abbreviations, so build on it. Two smaller differences belong here: on Windows an empty `TZ`
is the computer's own zone in mlr and UTC in snip; and `ENV["TZ"] = "No/Such_Zone"` inside a DSL function makes the function return
`(error)` in mlr, where snip stops with the error.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: needs a Go installation or a ZONEINFO folder on Windows, or a zone name that does not exist. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- With `ZONEINFO` naming a folder or an uncompressed zip, or `GOROOT` a Go installation, `strftime_local(0, "%Y-%m-%d %H %Z", "Asia/Tokyo")` gives `1970-01-01 09 JST` on Windows, pinned by unit tests over a small fixture.
- A `ZONEINFO` that does not exist falls back as mlr does, pinned by a unit test.
- Unit tests pin the empty `TZ` on Windows and the assignment inside a DSL function as mlr answers them.
- The line about it is gone from `KnownDifferences.txt`.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): needs a Go installation or a ZONEINFO folder on Windows, or a zone name that does not exist.
