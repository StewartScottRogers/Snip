---
id: BL-228
title: Port parsedatetime's date parsing (parseDate, parseDateText, inc, date and weekday partial parses) into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-226, BL-227]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDatesTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-228 — Port parsedatetime's date parsing (parseDate, parseDateText, inc, date and weekday partial parses) into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's ParseDateTimeCalendar parses dates as parsedatetime 2.6's parseDate, parseDateText, inc, _CalculateDOWDelta and the date, day and weekday partial parses do.

## Context

Ports Calendar.parseDate (393-481), parseDateText (482-550), _CalculateDOWDelta (684-736), inc (1870-1938), _evalDateStr, _evalDateStd, _evalDayStr, _evalWeekday (1103-1179), _partialParseDateStr, _partialParseDateStd, _partialParseDayStr and _partialParseWeekday (1412-1604) into Calendar/ParseDateTimeCalendarDates.cs, over BL-226 and BL-227. Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [x] Unit tests pin parseDate and parseDateText for 2015-01-01, 1/1/2015, 01/01/15, Jan 1 2015 and 1 January 2015 (with DOWParseStyle and the year rollover past the source date), inc across month ends and leap years, _CalculateDOWDelta for each style, and each partial parse's remaining text, value and context for today, tomorrow and a weekday, each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- Source read from the PyPI sdist parsedatetime-2.6.tar.gz (Apache-2.0, ADR-0092). Ported into Calendar/ParseDateTimeCalendarDates.cs: ParseDate, ParseDateText, CalculateDowDelta, EvalDateStr, EvalDateStd, EvalDayStr, EvalWeekday, PartialParseDateStr, PartialParseDateStd, PartialParseDayStr, PartialParseWeekday and Inc. ParseDateTimeCalendarDatesTests.cs pins each against the lines it cites. No Python runs on a lane, so every expected value is read from the source.
- Read from the source: CRE_DATE2's separators are `/`, `.` and `-` (line 2606), so parseDate('2015-01-01') is read year first as 2015-01-01 and raises no ValueError; parseDateText('2015-01-01') has no month name and raises AttributeError. CRE_DATE3 tries the day alternative before the year, so 'dec 5 15' reads as 15 December with no year.
- Choices (sensible defaults, no ADR needed): parseDate keeps Python ints as BigInteger. A valid date whose year does not fit in a C int raises OverflowError, where Python would put it into the struct_time unchecked (PythonStructTime holds C ints, as BL-227 decided). daysInMonth for such a year uses the year with the same remainder mod 400 near 2000, which has the same leap-year answer. inc takes a DateTime and double? months and years (float(None) becomes 0); timedelta(days=float) is rounded half to even to the microsecond, as CPython's accum does. Two source checks are left out and documented in the code, because neither can change a result and both would be uncoverable: _evalDayStr's StartTimeFromSourceTime branch (agate's Constants keeps it false), and _partialParseWeekday's `s not in dayOffsets` test (no en_US day word holds a weekday name).
- Gates: Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary reports 100% line, 100% branch, 0 failing members, worst CRAP 10. dotnet build is clean and the fast tests are green (60 projects). Linux/macOS CI: the tests touch no path, OS text or file system and the clock is a fake TimeProvider, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: cfb833ef abfc4037.
- 2026-12-17: Doing -> Done. parsedatetime's parseDate, parseDateText, inc, _CalculateDOWDelta and the date, day and weekday partial parses are ported and pinned
