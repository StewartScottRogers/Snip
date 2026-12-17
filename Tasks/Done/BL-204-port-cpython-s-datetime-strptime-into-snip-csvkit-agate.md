---
id: BL-204
title: Port CPython's datetime.strptime into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Strptime, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/Strptime]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-204 — Port CPython's datetime.strptime into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/Strptime parses a string with a format exactly as CPython 3.14's datetime.datetime.strptime does in the C locale, returning the datetime or raising its ValueError text.

## Context

csvkit's --date-format and --datetime-format reach agate's Date.cast and DateTime.cast, which call datetime.strptime(d, format) (csvkit never sets a locale, so LC_TIME is C). Port CPython 3.14 Lib/_strptime.py (TimeRE's directives, the C locale's LocaleTime names, %z, %f, %j, %U/%W, %G/%V/%u, the year and day defaults, the 'unconverted data remains' and 'does not match format' ValueErrors, the bad-directive errors) and the datetime construction. PSF licence is recorded already. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [x] Unit tests pin strptime for every directive _strptime supports, the defaults for missing fields (1900-01-01), %z offsets, and the ValueError text for a mismatch, unconverted data, a bad directive and an out-of-range day, each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- Source: CPython v3.14.0 `Lib/_strptime.py`, `Modules/_datetimemodule.c` and `Lib/re/_parser.py`, read
  under the PSF licence recorded in ADR-0079; every expected value is pinned from those lines (each
  test's DisplayName or comment names the line).
- Decisions in ADR-0096: `LocaleTime` pinned as the C locale gives it (so `%O*` are `''` because
  `LC_alt_digits == ()`, and `%C` is a bad directive, as in 3.14.0); `time.tzname` is a constructor
  argument of `StrptimeLocaleTime`, defaulting to a UTC clock; Python's pattern is translated for
  .NET (`(?P<`, `\s` as `str.isspace()`, `\G` anchor), and a group defined twice raises
  `re.PatternError` with `_parser.py`'s text and code-point position.
- API: `PythonStrptime.ParseDateTime`, `ParseDate` and `Parse` (the `_strptime` tuple, `StrptimeResult`).
  Known limit (ADR-0096): .NET's `\d` matches BMP digits only.
- No `[GeneratedRegex]`: the generated runner counts against the coverage gate, so the format
  escaping and directive scan are written by hand.
- Measured: Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary: 100% line, 100% branch,
  0 failing members, worst CRAP 10. Agate tests 427 passed; full solution build clean and the fast
  tests green (57 test projects). CI on Linux and macOS: the tests touch no file system, path or OS
  text, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 77997aa9 abfc4037.
- 2026-12-17: Doing -> Done. PythonStrptime ports CPython 3.14 datetime.strptime in the C locale with CPython's ValueError texts
