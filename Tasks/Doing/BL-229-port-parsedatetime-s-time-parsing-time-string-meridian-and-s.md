---
id: BL-229
title: Port parsedatetime's time parsing (time string, meridian and standard time partial parses) into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-226, BL-227]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarTimes.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarTimesTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-229 — Port parsedatetime's time parsing (time string, meridian and standard time partial parses) into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's ParseDateTimeCalendar parses times as parsedatetime 2.6's time string, meridian and standard time partial parses do.

## Context

Ports Calendar._evalTimeStr, _evalMeridian, _evalTimeStd (1180-1261), _partialParseTimeStr, _partialParseMeridian and _partialParseTimeStd (1605-1729) into Calendar/ParseDateTimeCalendarTimes.cs, over BL-226 and BL-227 (_extract_time, _pop_time_accuracy). Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [ ] Unit tests pin each partial parse's remaining text, value and context for 12:30, 12:30:45, 3pm, 3:15 a.m., noon and midnight, including times that do not parse, each citing its source line.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8d9ada32 abfc4037.
