---
id: BL-231
title: Port parsedatetime's Calendar.parse and parseDT into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-226, BL-227, BL-228, BL-229, BL-230]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarParse.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarParseTests.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarModifiers.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarModifiersTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-231 — Port parsedatetime's Calendar.parse and parseDT into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/ParseDateTime parses a string with a source time exactly as parsedatetime 2.6's Calendar(Constants(None), VERSION_CONTEXT_STYLE).parse and parseDT do, returning the value and the pdtContext (hasDate, hasTime).

## Context

Ports Calendar.parse (1778-1869) and parseDT (1730-1777) into Calendar/ParseDateTimeCalendarParse.cs over BL-226 to BL-230: the loop that tries each _partialParse in turn, the VERSION_CONTEXT_STYLE return and parseDT's datetime. The last part of BL-206. Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [x] Unit tests pin parseDT's value and context for numeric dates (2015-01-01, 1/1/2015, 01/01/15), month-name dates (Jan 1 2015, 1 January 2015), times (12:30, 3pm, 12:30:45), date and time together, a relative phrase (tomorrow, 3 days ago) and text it does not parse, each citing its source line.
- [x] ParseDateTimeCalendar.NestedParse (ADR-0118) calls the ported parse instead of raising NotImplementedError, and unit tests pin 3 days ago, next noon and eod friday through the real parse.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- From BL-230 (ADR-0118): _evalModifier calls self.parse through ParseDateTimeCalendar.NestedParse, which raises NotImplementedError until this task wires it. A property initializer cannot name an instance method, so set it to (s, t) => (Parse(...) value, context) in a constructor or make the initializer a lambda over this via a field set in ParseDateTimeCalendar's constructor; touches was widened to ParseDateTimeCalendarModifiers.cs and its tests for that.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: dd1f612a 4604d8df abfc4037.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: dd1f612a 4604d8df abfc4037.
- 2026-12-18: Doing -> Done. Calendar.parse and parseDT parse dates, times, relative phrases and modifiers through the real nested parse
