# Types/Strptime

CPython 3.14's `datetime.datetime.strptime` and `datetime.date.strptime` in the C locale, which
agate's `Date.cast` and `DateTime.cast` call for csvkit's `--date-format` and `--datetime-format`:
`Lib/_strptime.py` (`TimeRE`, `_strptime`, `_strptime_datetime_datetime`, `_strptime_datetime_date`)
and the checks of `Modules/_datetimemodule.c` it reaches, at tag v3.14.0. ADR-0096 records the
choices: the C locale's `LocaleTime` pinned, a UTC clock for `%Z` by default, and the translation of
Python's `re` pattern for .NET.

## Licences

- CPython 3.14: Python Software Foundation License Version 2, confirmed from `LICENSE` at tag v3.14.0
  (ADR-0079, the library's `CLAUDE.md`), which permits derivative works that keep the notice
  "Copyright (c) 2001 Python Software Foundation; All Rights Reserved".
