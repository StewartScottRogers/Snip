---
id: BL-226
title: Record parsedatetime 2.6's licence and port its en_US Constants, pdtContext and Calendar constructor into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/README.md, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Constants, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendar.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Constants, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-226 — Record parsedatetime 2.6's licence and port its en_US Constants, pdtContext and Calendar constructor into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/ParseDateTime holds parsedatetime 2.6's en_US Constants (every attribute and regular expression Constants(localeID=None, usePyICU=True) builds without PyICU), pdtContext and the Calendar constructor, with parsedatetime's licence recorded.

## Context

Ports pdt_locales/base.py and en_US.py (pdtLocale_en), __init__.py's _initSymbols and Constants (__init__'s regular expressions RE_SPECIAL, RE_UNITS, RE_QUNITS, RE_MODIFIER, RE_TIMEHMS, RE_TIMEHMS2, RE_NLP_PREFIX, RE_DATE4, RE_DATE3, RE_MONTH, RE_WEEKDAY, RE_NUMBER, RE_SPECIAL, RE_UNITS_ONLY, RE_DATE, RE_DAY, RE_DAY2, RE_TIME, RE_REMAINING, RE_RTIMEHMS, RE_RTIMEHMS2, RE_RDATE, RE_RDATE3, DATERNG1-3, TIMERNG1-4 and the rest it builds, daysInMonth, getSource), context.py's pdtContext and Calendar.__init__, context and currentContext (lines 247-295). Translate Python's re patterns to .NET Regex with the same matches (RegexOptions.IgnoreCase where parsedatetime compiles with re.IGNORECASE; ASCII-only \d and \s as Python 3 str patterns match Unicode digits: pin which). Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [x] parsedatetime's licence (Apache-2.0, and feedparser's notice for lines 74-245) and pinned release 2.6 are recorded in an ADR and in Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/README.md before its source is read.
- [x] Unit tests pin Constants' locale tables, daysInMonth (leap years), getSource and the match of each compiled pattern on a sample, and pdtContext's flags (hasDate, hasTime, dateTimeFlag), each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- Licence first: confirmed Apache-2.0 from LICENSE.txt, PKG-INFO and __init__.py's header in the PyPI sdist parsedatetime-2.6.tar.gz, and feedparser's notice ("Copyright (c) 2002-2006, Mark Pilgrim") at line 72; recorded in ADR-0092 and Types/ParseDateTime/README.md before reading any other source.
- Constants/ holds ParseDateTimeLocale (base.py + en_US.py), ParseDateTimeConstants (Constants, _initSymbols, daysInMonth, getSource, __getattr__ as Compiled(name)), PythonRegexPattern (re.escape and the Python-to-.NET pattern translation), ParseDateTimeContext (pdtContext), ParseDateTimeContextStack (pdtContextStack, per thread like threading.local) and PythonStructTime (time.struct_time and time.localtime() over an injected TimeProvider). pdtContext sits in Constants/ because touches names only that folder and ParseDateTimeCalendar.cs; README says so.
- Decision (ADR-0092): patterns stay in Python's syntax and are translated on compile; unnamed groups are named g<N> so .NET's group numbers equal Python's; \s, \w, \b and \B are spelt out to Python 3's str definitions (\s adds U+001C-U+001F; \w = isalnum or _), \d is Unicode Nd in both. Pinned in PythonRegexPatternTests.
- Default taken: Constants takes no localeID (agate passes None; only pdtLocale_en is ported), so the fallback is always en_US. re_values['now'] is a list, so it is ParseDateTimeLocale.ReValuesNow beside the string ReValues. Calendar's flag-style pdt20DeprecationWarning is not raised: CPython's default filters ignore a DeprecationWarning outside __main__, so it prints nothing. Calendar.context is RunInContext(body), which, like the generator, leaves the context on the stack when the body throws.
- Pattern samples were worked out from the source by hand (no Python on a lane), e.g. CRE_TIMEHMS2 on "5:30 a.m." finds "5:30 a" because \b after the final "." fails.
- Measured: Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary: 100% line, 100% branch, 0 failing, worst CRAP 10. dotnet build clean, fast tests green. The tests are platform-neutral (no paths; the time zone is a custom one built in the test).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 05cd8d8f 48ac280d abfc4037.
- 2026-12-17: Doing -> Done. Snip.Csvkit.Agate holds parsedatetime 2.6's en_US Constants, pdtContext and Calendar constructor, licence recorded in ADR-0092
