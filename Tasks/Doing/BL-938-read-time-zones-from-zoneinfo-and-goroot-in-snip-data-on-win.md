---
id: BL-938
title: Read time zones from ZONEINFO and GOROOT in snip data on Windows as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-251]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerSystemTimeZones.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerTimeZoneVariable.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerSystemTimeZonesTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerTimeZoneVariableTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed:
---
# BL-938 — Read time zones from ZONEINFO and GOROOT in snip data on Windows as mlr does

## Goal

`snip data` on Windows finds `Asia/Tokyo` in the time-zone database that `ZONEINFO` or a Go installation names, as mlr 6.24.0 does.

## Context

Snippy, the cookbook, reported on 2026-12-24 that every named time zone gives `(error)` in `snip data` on Windows. mlr does the same there without a
database, and Snip answered that `ZONEINFO` was on its board as BL-690. BL-928 then closed BL-690 without building it, and nobody noticed that a user waits for
it. By ADR-0395 what a user reports is a task, so this one takes its place.

ADR-0267 (BL-424) measured mlr. Go looks in the folder or uncompressed zip `ZONEINFO` names, then in the system's folders (none on Windows), then in
`lib/time/zoneinfo.zip` under `GOROOT`. The files are TZif, which `TimeZoneInfo` cannot load from a path; BL-251 brings TZif data to the time-zone seam, so build on it.
Not part of this task, and still a line in `KnownDifferences.txt`: an empty `TZ` on Windows, and `ENV["TZ"]` set to an unknown zone inside a DSL function.

## Acceptance criteria

- [ ] With `ZONEINFO` naming a folder or an uncompressed zip, or `GOROOT` a Go installation, `strftime_local(0, "%Y-%m-%d %H %Z", "Asia/Tokyo")` gives `1970-01-01 09 JST` on Windows, pinned by unit tests over a small fixture and by a differential test with the pinned mlr.
- [ ] A `ZONEINFO` that does not exist falls back as mlr does, and a damaged zip or TZif file gives an error and no crash, each pinned by a unit test.
- [ ] The part about `ZONEINFO` and `GOROOT` is gone from `KnownDifferences.txt`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- When it lands, tell Snippy (message 20261224T143256Z).

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 81b10527 363f147f a3feec61 45a3a303.
