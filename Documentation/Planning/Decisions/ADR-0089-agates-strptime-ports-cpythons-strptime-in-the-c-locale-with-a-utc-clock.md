# ADR-0089 — agate's strptime ports CPython's _strptime in the C locale with a UTC clock

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-204)

## Context

csvkit's `--date-format` and `--datetime-format` reach agate's `Date.cast` and `DateTime.cast`,
which call `datetime.datetime.strptime(d, format)`. CPython 3.14 implements it in
`Lib/_strptime.py` (PSF licence, ADR-0079) over the `re` module and the C `datetime` module. Its
`LocaleTime` reads the names, `%c`/`%x`/`%X`/`%r` and alternative digits from the C library's
`strftime` in the current `LC_TIME` locale, and the `%Z` names from `time.tzname`, which depend on
the machine's time zone. csvkit never calls `setlocale`, so `LC_TIME` is the C locale. Nothing in the
BCL parses Python's format directives, and `DateTime.ParseExact` neither accepts them nor gives
CPython's errors.

## Decision

- `Snip.Csvkit.Agate.UnitLibrary/Types/Strptime` translates `_strptime.py` at tag v3.14.0:
  `TimeRE` (`StrptimeTimeRE`), `_strptime` and `_strptime_datetime_datetime`/`_date`
  (`PythonStrptime`), the group loop (`StrptimeFields`), and the `datetime` checks it reaches
  (`StrptimeCalendar`, from `Modules/_datetimemodule.c`: `check_date_args`, `check_time_args`,
  `fromordinal`, `iso_to_ymd`, `new_timezone`, `delta_repr`). Every `ValueError` keeps CPython's text.
- `LocaleTime` is pinned as it stands in the C locale (`StrptimeLocaleTime`) rather than derived
  from a `strftime` port: English names, `am`/`pm`, `LC_alt_digits == ()` (so every `%O` directive
  is `''`, as `__seqToRE` returns for an empty list), `%c` = `%a %b %d %H:%M:%S %Y`, `%x` =
  `%m/%d/%y`, `%X` = `%H:%M:%S`, `%r` = `%I:%M:%S %p` — what `__calc_date_time` derives from glibc's
  and macOS's C locale.
- `time.tzname` and `time.daylight` are constructor arguments; the default is a UTC clock,
  `('UTC', 'UTC')` without daylight time, which `%Z` makes match `utc` and `gmt` only. A host that
  wants the machine's zone names passes them; the datetime returned does not depend on them, since
  `datetime.__str__` never prints a zone name.
- Python's `re` pattern is built as CPython builds it, then translated for .NET: `(?P<name>` becomes
  `(?<name>`, `\s` becomes `[\s\x1c-\x1f]` (Python's `\s` is `str.isspace()`), the match is anchored
  with `\G`, and a group name used twice raises `re.PatternError` with `_parser.py`'s text and
  position in code points. `\d` is Unicode `Nd` in both; .NET's matches BMP digits only, so a digit
  outside the BMP (U+1D7CE and the like) matches in CPython and not here.
- The `DeprecationWarning` `pattern()` issues for `%d` without a year is not written: Python hides
  `DeprecationWarning` outside `__main__`, so csvkit never shows it.

## Consequences

`PythonStrptime.ParseDateTime` and `ParseDate` give agate's date and datetime casts CPython's
results and errors with no package. A locale other than C would need `LocaleTime` derived from that
locale's `strftime`, which csvkit never asks for.
