---
id: BL-396
title: Honour TZ for jq's local-time builtins in snip json on Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-222]
touches: [Documentation/Planning/Decisions/README.md, Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Documentation/Planning/Decisions/ADR-0230-snip-json-reads-tz-on-windows-as-the-universal-c-runtime-does.md, Original/Jq/Snip.Jq.UnitLibrary/JqSystem.cs, Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-396 — Honour TZ for jq's local-time builtins in snip json on Windows

## Goal

On Windows, `snip json`'s local-time builtins (`localtime`, `strflocaltime`, `mktime` of local fields, `%Z`/`%z`) read the zone `TZ` names, as jq-1.8.2's Universal C Runtime does.

## Context

Found by BL-222's differential tests (`Conformance/Jq/Snip.Conformance.Jq.IntegrationTests`, the ignored `DateBuiltins_InTheZoneTzNames_MatchesJqOnWindows`). Measured 2026-12-18 on Windows 11 (system zone US Mountain Standard Time) with the pinned jq.exe: `TZ=EST5EDT jq -nc '1425599621 | localtime, strflocaltime("%H %Z %z"), (localtime | mktime)'` prints `[2015,2,5,18,53,41,4,63]`, `"18 EST ..."`, `1425581621`; `TZ=UTC0` gives hour 23 and `UTC`. snip ignores `TZ` on Windows (.NET's `TimeZoneInfo.Local` does not read it) and answers in the system zone (hour 16, `US Mountain Standard Time`). With `TZ` unset both agree. The C runtime's `TZ` syntax is `tzn[+|-]hh[:mm[:ss]][dzn]` (Microsoft's `_tzset` documentation); with a daylight name it applies US rules. Give `JqSystem` (or the `TimeProvider` the Dates builtins receive, ADR-0152) a zone built from `TZ` on Windows; measure `%z` and `%Z` for the forms before pinning. On Linux and macOS .NET already reads `TZ` (BL-316 owns their answers).

## Acceptance criteria

- [x] A unit test in Snip.Jq.UnitTests pins, through JqCommand with `TZ=EST5EDT` on the Windows platform seam, the measured output of `1425599621 | localtime, strflocaltime("%H %Z %z"), (localtime | mktime)`.
- [x] `DateBuiltins_InTheZoneTzNames_MatchesJqOnWindows` in Conformance/Jq has its `[Ignore]` removed and passes against jq-1.8.2.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.UnitLibrary passes every gate.

## Notes

- `touches` widened to `Snip.Jq.Builtins.Dates` (no other task in Doing names it): a `TimeZoneInfo` cannot hold what the runtime reads from `TZ` (seconds, more than 14 hours, its answer for the skipped hour), so the zone is a type of that library. ADR-0230 holds the measurements, the decision and the known differences.
- Found on the way and fixed: fields `mktime` refuses are written with the daylight name and offset, also with `TZ` unset.
- The parser cannot serve BL-596: the runtime takes any three characters as a name and ignores a POSIX rule. Said in that task too.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 732fbf90 d18a6f9c f7529e65.
- 2026-12-22: Doing -> Done. snip json's local-time builtins use the zone TZ gives on Windows, as jq-1.8.2 does
