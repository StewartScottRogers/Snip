---
id: BL-319
title: Add SQLite's date and time functions to Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/DateTime, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/DateTime, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Numeric/AbsFunctionTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-319 — Add SQLite's date and time functions to Snip.Csvkit.Sql

## Goal

One file per function: date, time, datetime, julianday, unixepoch, strftime, timediff and the time-value parser with modifiers (+N days, start of month, weekday N, unixepoch, localtime, utc, subsec).

## Context

Source: sqlite.org lang_datefunc. 'now' reads an injected TimeProvider; localtime/utc use an injected TimeZoneInfo, never ambient state. csvsql inserts dates, datetimes and times as ISO text, so queries over them need these. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin every documented time-string format and modifier with fixed TimeProvider input, citing lang_datefunc.
- [x] Unit tests pin invalid input returning NULL and strftime's format letters.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. System.DateTime/DateTimeOffset, TimeProvider, TimeZoneInfo, System.Globalization.JulianCalendar is not SQLite's Julian day: compute the Julian day number by the documented formula.

Oracle: the sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip) and its documentation, as the sibling groups used; no SQLite source was read. `TZ=EST5EDT` gave the local time rows. ADR-0170 records the decisions.

Touches widened by `AbsFunctionTests.cs` (one row: the library's one uncovered branch, an upper-case exponent in `SqlNumericPrefix`, was there before this task) and the ADR folder; no task in Doing touched either.

Left out, filed: BL-435 (one `now` per statement, `date(*)`) and BL-436 (last digit of a REAL's text).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-21: Backlog -> Doing. Criteria at claim: 9a914782 f3fa2907 f8e0fa2e.
- 2026-12-21: Doing -> Done. date, time, datetime, julianday, unixepoch, strftime and timediff answer as sqlite3 3.50.4 does, on an injected clock and time zone
