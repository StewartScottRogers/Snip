---
id: BL-251
title: Give Miller's %Z the tz database abbreviation through the time-zone seam
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-200]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/IMillerTimeZoneLookup.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time/MillerTimeZone.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time/MillerTimeZoneTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-251 — Give Miller's %Z the tz database abbreviation through the time-zone seam

## Goal

`strftime_local` and its kin write `%Z` as Go does (`IST` for Asia/Kolkata, `GMT` for Africa/Abidjan) on every platform, from the tz database's own abbreviations.

## Context

Follow-up to BL-200 and ADR-0110. `TimeZoneInfo` carries no tz abbreviation, so `MillerTimeZone.OffsetAt` falls back to Go's numeric form (`+0530`) or `UTC` when the platform's zone name is a long ICU name, where mlr 6.24.0 on Linux prints `IST` (measured: `strftime_local(1500000000, "%Z", "Asia/Kolkata")` gives `IST`). The fix lets `IMillerTimeZoneLookup` give the abbreviation for an instant (read from the zone's TZif data by the host's implementation), and `MillerTimeZone` prefer it. Measure with the pinned mlr 6.24.0 Linux release (the Windows binary has no zone database).

## Acceptance criteria

- [ ] The time-zone seam can give a zone's tz abbreviation at an instant, and `%Z` uses it when given, keeping ADR-0110's fallback otherwise.
- [ ] Unit tests pin `IST` for Asia/Kolkata and `GMT` for Africa/Abidjan through a fake lookup, as measured with the pinned mlr.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed library.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-23: Deferred -> Backlog. BL-690, a Normal task, depends on it.
- 2026-12-24: Backlog -> Deferred. Low priority: the only task that needed it, BL-690, was closed by the rule of ADR-0395 (BL-928). Revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. BL-938, a Normal task, needs it.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 132a50be c21d4e73 a37f694f.
