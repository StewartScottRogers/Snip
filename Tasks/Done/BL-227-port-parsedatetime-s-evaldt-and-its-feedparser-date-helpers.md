---
id: BL-227
title: Port parsedatetime's _evalDT and its feedparser date helpers into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-226]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarEvalDT.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/FeedparserDates.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarEvalDTTests.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/FeedparserDatesTests.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Constants/ParseDateTimeConstants.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-227 — Port parsedatetime's _evalDT and its feedparser date helpers into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's ParseDateTimeCalendar evaluates a date-time string to a source time as parsedatetime 2.6's _evalDT does, with the feedparser helpers it calls.

## Context

Ports __init__.py lines 74-245 (_extract_date, _extract_time, _pop_time_accuracy, _parse_date_w3dtf, _parse_date_rfc822) and Calendar._evalDT (lines 1016-1066) into Calendar/ParseDateTimeCalendarEvalDT.cs and Calendar/FeedparserDates.cs, over BL-226's Constants and Calendar. Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [x] Unit tests pin _evalDT's struct time and context for an RFC 822 date, a W3C-DTF date, a date-time with no match (sourceTime falls back to now) and an explicit sourceTime, and _pop_time_accuracy's context, each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- Touches widened by ParseDateTimeConstants.cs: _evalDT's time.localtime() and _extract_date's time.gmtime() need the clock the constants hold privately, so it gained one read-only TimeProvider property. No task in Doing on origin/work/dark-factory names that file.
- FeedparserDates (internal static) ports _extract_date, _extract_time, _pop_time_accuracy, _parse_date_w3dtf, _parse_date_rfc822 and CPython 3.14's email.utils.parsedate_tz/_parsedate_tz (Lib/email/_parseaddr.py, PSF licence already recorded); ParseDateTimeCalendarEvalDT.cs is Calendar._evalDT as EvalDT(string, PythonStructTime?).
- Decisions (ADR-0093): int() is ported to BigInteger (Nd digits, underscores, 4,300-digit limit); struct-time fields go through CPython's "i" converter, so a field past a C int raises its OverflowError at _evalDT (64-bit C long on every platform); the W3C-DTF Julian branch raises the TypeError time.mktime raises on its float month; isdigit is CharUnicodeInfo.GetDigitValue >= 0; tz.upper() is ToUpperInvariant (only feeds the offset _evalDT drops).
- Worked from the source by hand (no Python on a lane): "20240115T102030Z" is not W3C-DTF because the julian alternative takes "011" first; "Mon. 15 Jan ..." is None because parsedate_tz reads the unstripped text; "2024-01-15T10:20:30Z" is not RFC 822 and falls to W3C-DTF; a date-only W3C-DTF still sets all six accuracies.
- Measured: Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary: 100% line, 100% branch, 0 failing, worst CRAP 10. dotnet build clean (0 warnings), fast tests green. Tests are platform-neutral (no paths or OS text; the clock is the custom-zone FixedTimeProvider), which covers CI on Linux and macOS.
- Types/ParseDateTime/README.md (outside touches) still holds: Calendar/ is one partial class with one file per part.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ab9f389f abfc4037.
- 2026-12-17: Doing -> Done. Snip.Csvkit.Agate's ParseDateTimeCalendar.EvalDT evaluates RFC 822 and W3C-DTF dates as parsedatetime 2.6's _evalDT does, with the feedparser helpers
