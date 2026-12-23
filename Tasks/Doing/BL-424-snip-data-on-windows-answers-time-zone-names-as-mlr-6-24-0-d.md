---
id: BL-424
title: snip data on Windows answers time zone names as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerSystemTimeZones.cs, Original/Miller/Snip.Miller.UnitTests/MillerSystemTimeZonesTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-424 — snip data on Windows answers time zone names as mlr 6.24.0 does

## Goal

snip data's named time zones give mlr 6.24.0's answers on each platform, or an ADR records why they differ.

## Context

Measured in BL-176 on Windows: mlr -n put 'end{print strftime_local(0, "%Y-%m-%d %H", "Asia/Tokyo")}' prints (error), and mlr -n --tz Asia/Tokyo with a local-time function exits 1 with 'mlr: TZ environment variable appears malformed: "Asia/Tokyo"'. The Windows mlr.exe build has no zone database. MillerSystemTimeZones uses TimeZoneInfo.TryFindSystemTimeZoneById, which finds the zone. Decide whether to match the Windows binary or the Linux one (where the zone exists), record it in an ADR, and pin it.

## Acceptance criteria

- [ ] An ADR records how snip data resolves named time zones on Windows, Linux and macOS.
- [ ] The two measured command lines give the decided output, pinned by unit tests.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 875b70e8 35b70c19.
