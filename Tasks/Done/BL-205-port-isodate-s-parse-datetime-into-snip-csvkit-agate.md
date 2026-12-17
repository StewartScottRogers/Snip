---
id: BL-205
title: Port isodate's parse_datetime into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/IsoDate]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-205 — Port isodate's parse_datetime into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/IsoDate parses a string exactly as isodate's parse_datetime does, returning the datetime or raising.

## Context

agate's DateTime.cast falls back to isodate.parse_datetime when parsedatetime does not match the whole value. Confirm and record isodate's licence first, pin its release in an ADR, then translate isodate/isodatetime.py's parse_datetime with the parse_date (its year digits and expanded years, calendar, ordinal and week dates) and parse_time (reduced accuracy, decimal fractions, the tz designators Z and +hh:mm) it calls, and the ISO8601Error it raises. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [x] isodate's licence and pinned release are recorded in an ADR and in Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/README.md before its source is read.
- [x] Unit tests pin parse_datetime for basic and extended dates and times, week and ordinal dates, fractional seconds, Z and offset zones, and the error for a value without a T or with an invalid part, each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- isodate pinned at 0.7.2 (newest `isodate>=0.5.4` allows), BSD-3-Clause from PyPI; recorded in ADR-0089 and Types/IsoDate/README.md before the source was read. Source read from github.com/gweis/isodate tag 0.7.2; CPython 3.14.0 `_datetimemodule.c` read for `date()`/`time()` error text.
- Ported: `IsoDateTime.ParseDateTime`, `IsoDates.ParseDate` (yeardigits, expanded, defaultmonth/day), `IsoTime.ParseTime`, `IsoTzInfo.BuildTzInfo`, `Iso8601Error`; `ContextDecimal` reproduces the 28-digit ROUND_HALF_EVEN Decimal arithmetic of parse_time (so a fraction that rounds up gives second 60 or microsecond 1000000 errors as Python does).
- Decisions (ADR-0089): offset of a day or more raises ValueError at parse (PythonDateTime cannot hold it; Python raises on first use); yeardigits limited to 3..9.
- Checks: Snip.Csvkit.Agate.UnitTests 364 passed; Measure-CodeQuality -Library Snip.Csvkit.Agate.UnitLibrary 0 failing members (CheckDate split for complexity); solution build clean, fast tests green. Tests are pure string parsing, platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 24225264 c2d84f2d abfc4037.
- 2026-12-17: Doing -> Done. isodate 0.7.2's parse_datetime is ported into Snip.Csvkit.Agate Types/IsoDate with pinned unit tests
