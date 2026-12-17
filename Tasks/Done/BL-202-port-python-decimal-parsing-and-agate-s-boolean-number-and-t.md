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
completed: 2026-12-17
---
# BL-202 — Port Python Decimal parsing and agate's Boolean, Number and Text types into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/Values holds Python's date, datetime, timedelta and decimal.Decimal values and casts a string exactly as agate 1.14.2's DataType null handling, Boolean, Number (en_US) and Text do.

## Context

Ports agate/data_types/base.py (DEFAULT_NULL_VALUES, null_values lowered, DataType.test over CastError), boolean.py, number.py and text.py, and the Python values the later type tasks share: decimal.Decimal parsed from a string (CPython 3.14 Lib/_pydecimal.py's string grammar: sign, digits, underscores, exponent, Infinity, NaN, sNaN) with its str(), datetime.date, datetime.datetime (naive or with a fixed UTC offset) and datetime.timedelta with their isoformat() and str(). Number's group and decimal symbols for en_US are ',' and '.'; other -L locales are BL-208's, so put the locale lookup in its own file, Types/Values/AgateNumberLocale.cs, that BL-208 extends. CastError keeps agate's message text. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [x] Unit tests pin the default null values "", na, n/a, none, null and . (case-insensitive, after strip) becoming null in Boolean, Number and Text, a null_values list emptied as csvkit' --blanks builds it, and one appended as --null-value appends it.
- [x] Unit tests pin Boolean.cast (true and false values, commas removed, CastError text), Text.cast (cast_nulls on and off) and Number.cast for en_US grouped numbers (1,234.5), currency symbols, %, a leading -, no_leading_zeroes and Decimal's string grammar, each citing its source line.
- [x] Unit tests pin str() of a Decimal (digits and exponent kept as parsed) and isoformat() and str() of a date, a datetime with and without a UTC offset, and a timedelta (days, seconds, microseconds, negative).
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- Done in `Types/Values`: `AgateDataType` (null values lowered, `Test` over `AgateCastException`, which is
  `CastError`), `AgateNullValues` (DEFAULT_NULL_VALUES and csvkit's `get_column_types` list for
  `--blanks`/`--null-value`), `AgateBoolean`, `AgateNumber`, `AgateText`, `AgateNumberLocale` (en_US only;
  others throw `NotSupportedException` naming BL-208), `PythonDecimal` (+ `PythonDecimalParser`,
  `PythonDecimalContext`, `PythonDecimalKind`), `PythonDate`, `PythonDateTime`, `PythonTimeDelta`, and
  `PythonStrings` (Python's `strip`, `strip(chars)`, `lower` with U+0130 and final sigma).
- Sources read: agate 1.14.2 `data_types/{base,boolean,number,text}.py`, `exceptions.py`; CPython v3.14.0
  `Lib/_pydecimal.py`; csvkit 2.2.0 `cli.py` lines 352-358. Every expected value is pinned from them.
- Decisions (ADR-0084): Babel pinned at 2.19.0 (BSD-3-Clause), its source not read; only en_US's `,`/`.`
  taken. `Number.cast`'s `Decimal(d) * sign` is ported as `PythonDecimal.MultiplyBySign` with `_fix` in the
  default context (28-digit HALF_EVEN rounding, Emax/Etiny), so `decimal.Overflow` escapes `cast` as in
  agate. Decimal exception text is the C `_decimal` module's (what CPython runs); `_pydecimal`'s 4300-digit
  `int()` limit is not ported, as the C module has none. Casts take `string?` (csvkit feeds strings); the
  int/float/bool/Decimal input branches of `cast` are not ported.
- Currency symbols strip in agate's list order, so `"£¥0.25"` keeps its `¥` (`¥` is tried before `£`)
  and is a CastError; a unit test pins it.
- Python's timedelta has no `isoformat()`; its `str()` is pinned (days, seconds, microseconds, negative).
- Case-insensitive grammar letters follow `sre`: lower case plus U+0131 for `i` and U+017F for `s`.
- Gates: `Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary` reports 0 failing members
  (302 tests). Solution build clean and fast tests green on Windows (54 test projects); the tests touch no
  file system, path or process, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: cec01376 bb503fe8 039b99c6 abfc4037.
- 2026-12-17: Doing -> Done. agate's Boolean, Number (en_US), Text and null values, and Python's Decimal, date, datetime and timedelta, are ported in Snip.Csvkit.Agate Types/Values
