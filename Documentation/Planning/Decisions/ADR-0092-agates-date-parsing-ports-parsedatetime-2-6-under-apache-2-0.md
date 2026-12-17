# ADR-0092 — agate's date parsing ports parsedatetime 2.6, under Apache-2.0

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-226)

## Context

agate 1.14.2's `Date` and `DateTime` data types parse text with
`parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE)`.
agate requires `parsedatetime>=2.1,!=2.5`. csvkit passes no locale and does not install PyICU,
so parsedatetime falls back to its built-in `pdtLocale_en`. ADR-0003 asks for an upstream's
licence to be confirmed and recorded before its source is read.

## Decision

- parsedatetime is pinned at **2.6**, the newest release `parsedatetime>=2.1,!=2.5` allows on
  2026-12-17 (PyPI sdist `parsedatetime-2.6.tar.gz`).
- Its licence is the **Apache License 2.0**, confirmed from `LICENSE.txt` in that sdist, from
  `PKG-INFO` (`License: Apache License 2.0`) and from the header of `parsedatetime/__init__.py`
  ("Copyright 2004-2019 Mike Taylor", "Licensed under the Apache License, Version 2.0").
  Apache-2.0 permits a derivative work that keeps the licence text, the copyright notices and a
  statement of the changes made.
- Lines 74-245 of `parsedatetime/__init__.py` (`_parse_date_w3dtf`, `_parse_date_rfc822` and
  their helpers) are marked "Copied from feedparser.py / Universal Feedparser / Copyright (c)
  2002-2006, Mark Pilgrim, All rights reserved." Universal Feedparser 4.1, from which they come,
  is under a BSD-2-Clause-style licence; its notice is kept beside parsedatetime's.
- The port lives in `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/` and
  translates the source literally, as the library's other parts do. Only `pdtLocale_en`
  (`pdt_locales/base.py` and `en_US.py`) is ported, and `usePyICU` is treated as false since
  PyICU is absent.
- The patterns stay in Python's syntax in the C# source and `PythonRegexPattern.ToDotNet`
  translates them when `Constants.__getattr__` compiles one: `(?P<name>` and `(?P=name)` take .NET's
  syntax; each unnamed group is named `g` and its Python number, so .NET numbers every group as
  Python does; Python 3's Unicode `\s` (`str.isspace()`, which adds U+001C to U+001F to .NET's `\s`)
  and `\w` (`str.isalnum()` or `_`: letters, decimal digits, letter and other numbers, no marks or
  connector punctuation), and the `\b` and `\B` built on that `\w`, are spelt out as classes and
  lookarounds. `\d` is Unicode `Nd` in both and is kept. `re.IGNORECASE` becomes
  `RegexOptions.IgnoreCase | CultureInvariant`, `re.VERBOSE` `IgnorePatternWhitespace`.

## Consequences

- Whatever ships this library carries parsedatetime's Apache-2.0 licence text and Mike Taylor's
  copyright notice, and Mark Pilgrim's feedparser notice for the parts ported from lines 74-245.
- `Types/ParseDateTime/README.md` records the same licence and pin for readers of the folder.
