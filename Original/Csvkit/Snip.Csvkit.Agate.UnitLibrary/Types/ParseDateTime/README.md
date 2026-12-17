# Types/ParseDateTime

parsedatetime **2.6** (PyPI sdist `parsedatetime-2.6.tar.gz`), ported for agate 1.14.2's `Date` and
`DateTime` types, which build `Calendar(constants=Constants(localeID=None),
version=VERSION_CONTEXT_STYLE)`. Only the built-in `pdtLocale_en` locale is ported; PyICU is absent.

## Licence (ADR-0088)

parsedatetime is under the Apache License 2.0 (`LICENSE.txt`), "Copyright 2004-2019 Mike Taylor".
Lines 74-245 of `parsedatetime/__init__.py` are copied from Universal Feedparser and carry
"Copyright (c) 2002-2006, Mark Pilgrim, All rights reserved." Whatever ships this library keeps
both notices and the Apache-2.0 licence text.

## Layout

- `Constants/` — `pdt_locales/base.py`, `en_US.py` and `__init__.py`'s `Constants` and
  `_initSymbols`: the locale tables, the compiled patterns, `daysInMonth` and `getSource`.
- `Calendar/` — `Calendar`, one partial class `ParseDateTimeCalendar` with one file per part.
  `ParseDateTimeCalendar.cs` holds `Calendar.__init__`, `context` and `currentContext`.
- `Constants/ParseDateTimeContext.cs` — `context.py`'s `pdtContext`.
