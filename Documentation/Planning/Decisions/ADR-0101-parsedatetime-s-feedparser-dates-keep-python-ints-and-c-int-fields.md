# ADR-0101 — parsedatetime's feedparser dates read Python ints and give C-int struct times

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-227)

## Context

parsedatetime 2.6's `Calendar._evalDT` (`__init__.py` lines 1016-1066) reads text first with
`_parse_date_rfc822`, which ends in CPython's `email.utils.parsedate_tz`, then with
`_parse_date_w3dtf`. Both are copied from Universal Feedparser (lines 74-245). Three points of
their Python have no direct .NET counterpart:

1. `parsedate_tz` calls `int()` on arbitrary words, so a field can be any Python int: Unicode
   decimal digits, underscores between digits, and no size limit short of 4,300 digits.
   `PythonStructTime`, the `struct_time` the calendar passes about, holds C `int`s.
2. `_extract_date`'s Julian-day branch sets `month = julian / 30 + 1`, a float under Python 3,
   and passes it to `time.mktime`.
3. `str.isdigit()` (used on the year's first character) is true for Unicode digits that `int()`
   refuses, such as `²`.

## Decision

- `int()` is ported as `FeedparserDates.ParsePythonInt`, to a `BigInteger`: an optional sign,
  Unicode decimal digits (category Nd, also outside the BMP) with single underscores between
  them, `None` (null) for anything else and past 4,300 digits.
- The fields of `parsedate_tz`'s tuple go into a `PythonStructTime` through CPython's `"i"`
  argument converter (`Python/getargs.c`), which every consumer of a `struct_time` field runs:
  past a 64-bit C long, `OverflowError: Python int too large to convert to C long`; past a C int,
  `OverflowError: signed integer is greater than maximum` or `... less than minimum`. The error
  is raised as the tuple is built rather than where a later consumer reads it. The 64-bit long is
  Linux's and macOS's; it is taken on every platform so Snip answers the same everywhere.
- The Julian-day branch raises what `time.mktime` raises on its first pass of the loop:
  `TypeError: 'float' object cannot be interpreted as an integer` (`PyLong_AsLong` on a float in
  the `"i"` converter). No `mktime` or `gmtime` is ported for it.
- `str.isdigit()` is `CharUnicodeInfo.GetDigitValue(text, 0) >= 0`, which is true for digits of
  Unicode numeric type Decimal and Digit, as `isdigit` is.
- `tz.upper()` is `ToUpperInvariant()`. It only feeds the time-zone offset, which `_evalDT` drops.
- `time.localtime()` and `time.gmtime()` read the `TimeProvider` of the calendar's
  `ParseDateTimeConstants` (`ParseDateTimeConstants.TimeProvider`).

## Consequences

`_evalDT` gives the same struct times and contexts as parsedatetime for every date whose fields
fit a C int; a field past one raises at `_evalDT` instead of further on. Unit tests in
`FeedparserDatesTests` and `ParseDateTimeCalendarEvalDTTests` pin each case from the cited lines.
