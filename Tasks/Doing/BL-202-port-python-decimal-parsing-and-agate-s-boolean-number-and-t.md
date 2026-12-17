---
id: BL-202
title: Port Python Decimal parsing and agate's Boolean, Number and Text types into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-140]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Values, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/Values]
requirement: none
created: 2026-12-17
completed:
---
# BL-202 — Port Python Decimal parsing and agate's Boolean, Number and Text types into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/Values holds Python's date, datetime, timedelta and decimal.Decimal values and casts a string exactly as agate 1.14.2's DataType null handling, Boolean, Number (en_US) and Text do.

## Context

Ports agate/data_types/base.py (DEFAULT_NULL_VALUES, null_values lowered, DataType.test over CastError), boolean.py, number.py and text.py, and the Python values the later type tasks share: decimal.Decimal parsed from a string (CPython 3.14 Lib/_pydecimal.py's string grammar: sign, digits, underscores, exponent, Infinity, NaN, sNaN) with its str(), datetime.date, datetime.datetime (naive or with a fixed UTC offset) and datetime.timedelta with their isoformat() and str(). Number's group and decimal symbols for en_US are ',' and '.'; other -L locales are BL-208's, so put the locale lookup in its own file, Types/Values/AgateNumberLocale.cs, that BL-208 extends. CastError keeps agate's message text. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [ ] Unit tests pin the default null values "", na, n/a, none, null and . (case-insensitive, after strip) becoming null in Boolean, Number and Text, a null_values list emptied as csvkit' --blanks builds it, and one appended as --null-value appends it.
- [ ] Unit tests pin Boolean.cast (true and false values, commas removed, CastError text), Text.cast (cast_nulls on and off) and Number.cast for en_US grouped numbers (1,234.5), currency symbols, %, a leading -, no_leading_zeroes and Decimal's string grammar, each citing its source line.
- [ ] Unit tests pin str() of a Decimal (digits and exponent kept as parsed) and isoformat() and str() of a date, a datetime with and without a UTC offset, and a timedelta (days, seconds, microseconds, negative).
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: cec01376 bb503fe8 039b99c6 abfc4037.
