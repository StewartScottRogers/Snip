---
id: BL-230
title: Port parsedatetime's units and modifiers (_buildTime, _evalModifier, unit partial parses) into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-226, BL-227, BL-228]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarUnits.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarModifiers.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarUnitsTests.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime/Calendar/ParseDateTimeCalendarModifiersTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-230 — Port parsedatetime's units and modifiers (_buildTime, _evalModifier, unit partial parses) into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's ParseDateTimeCalendar parses units, quantity units and modifiers as parsedatetime 2.6's _buildTime, _evalModifier and the unit and modifier partial parses do.

## Context

Ports Calendar._convertUnitAsWords (296-323), _buildTime (324-392), _quantityToReal (737-760), _evalModifier (761-1015), _evalUnits, _evalQUnits (1067-1102), _UnitsTrapped (1262-1282), _partialParseModifier, _partialParseUnits and _partialParseQUnits (1283-1411) into Calendar/ParseDateTimeCalendarUnits.cs and Calendar/ParseDateTimeCalendarModifiers.cs, over BL-226, BL-227 and BL-228 (inc, _CalculateDOWDelta, parseDate). Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [ ] Unit tests pin 3 days ago, in 2 weeks, 5 minutes, next month, last friday, end of month and a modifier with nothing after it (value, context and remaining text), each citing its source line.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b7b5c2d9 abfc4037.
