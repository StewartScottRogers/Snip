# ADR-0094 — agate's ISO datetime fallback ports isodate 0.7.2

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-205)

## Context

agate 1.14.2's `DateTime.cast` falls back to `isodate.parse_datetime` when parsedatetime does not
match the whole value. agate's `pyproject.toml` requires `isodate>=0.5.4`. ADR-0003 asks for a
library's licence to be confirmed and recorded before its source is read.

## Decision

- isodate is pinned at **0.7.2**, the newest release `isodate>=0.5.4` allows on 2026-12-17 (PyPI
  `https://pypi.org/pypi/isodate/json`).
- Its licence is BSD-3-Clause, confirmed from PyPI's `license` field for 0.7.2: "Copyright (c) 2021,
  Hugo van Kemenade and contributors / Copyright (c) 2009-2018, Gerhard Weis and contributors /
  Copyright (c) 2009, Gerhard Weis. All rights reserved." with the three BSD conditions. It permits a
  derivative work that keeps the copyright notice, the conditions and the disclaimer.
- `Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate` translates isodate 0.7.2's `parse_datetime`
  (`isodatetime.py`), with the `parse_date` (`isodates.py`), `parse_time` (`isotime.py`) and
  `TZ_REGEX` and `build_tzinfo` (`isotzinfo.py`) it calls and the `ISO8601Error` (`isoerror.py`) it
  raises, literally, each method citing the function it ports. Python's regular expressions are
  translated to .NET's with `RegexOptions.CultureInvariant` and `\d` restricted to what Python's `str`
  pattern `\d` matches, so the patterns match the same strings.
- A Python `ValueError` that isodate lets escape (an out-of-range month, day or hour through
  `datetime`'s constructor) is raised as a `PythonException` with `ValueError` and CPython's text.

## Consequences

- Whatever ships this library carries isodate's BSD-3-Clause notice beside agate's and CPython's.
- The isodate port reaches only what `parse_datetime` reaches; isodate's durations and formatting
  are not ported, since agate does not call them.
- isodate's `FixedOffset` accepts any two-digit hour, so `parse_datetime` returns a datetime with an
  offset of a day or more, and Python raises `ValueError` ("offset must be a timedelta strictly
  between ..., not datetime.timedelta(...)", `call_utcoffset`) on the offset's first use. Since
  `PythonDateTime` cannot hold such an offset, `IsoDateTime.ParseDateTime` raises that `ValueError`
  at parse instead.
- `parse_date`'s `yeardigits` is limited to 3 to 9: below 3 the century pattern matches an empty
  string (Python's `int('')` fails), and above 9 a year no longer fits the C `int` `date()` takes.
  agate always calls it with the default 4.
