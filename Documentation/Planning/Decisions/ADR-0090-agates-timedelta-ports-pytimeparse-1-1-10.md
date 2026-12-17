# ADR-0090 — agate's TimeDelta ports pytimeparse 1.1.10's parse

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-203)

## Context

agate 1.14.2's `TimeDelta.cast` (`agate/data_types/time_delta.py`) calls `pytimeparse.parse` and
builds a `datetime.timedelta` from the seconds it returns. agate's `pyproject.toml` requires
`pytimeparse>=1.1.5`. ADR-0003 asks that a library's licence be confirmed and recorded before its
source is read.

## Decision

- pytimeparse is pinned at **1.1.10**, the newest release `pytimeparse>=1.1.5` allows on 2026-12-17
  (PyPI, uploaded 2026-10-17).
- Its licence is MIT, confirmed from `LICENSE.rst` in the 1.1.10 sdist
  ("Copyright (c) 2014 Will Roberts") and PyPI's classifier. MIT permits a translation that keeps
  the copyright notice and permission notice, so `pytimeparse/timeparse.py` is translated literally
  into `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/TimeParse`.
- .NET's `Regex` stands in for Python's `re`, with each pattern kept as written. Python's `\d` and
  `\s` are Unicode-aware for a `str` pattern, as .NET's are by default; Python's `$` matches before a
  final `\n`, as .NET's does without `RegexOptions.Multiline`; named groups `(?P<name>...)` become
  `(?<name>...)`. Python's `re.I` is `RegexOptions.IgnoreCase` with the invariant culture.

## Consequences

- `PyTimeParse.Parse` returns the seconds as Python's int (a `long`), float (a `double`) or None.
- Whatever ships this library carries pytimeparse's MIT notice beside agate's and csvkit's.
