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
completed: 2026-12-17
---
# BL-230 — Port parsedatetime's units and modifiers (_buildTime, _evalModifier, unit partial parses) into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's ParseDateTimeCalendar parses units, quantity units and modifiers as parsedatetime 2.6's _buildTime, _evalModifier and the unit and modifier partial parses do.

## Context

Ports Calendar._convertUnitAsWords (296-323), _buildTime (324-392), _quantityToReal (737-760), _evalModifier (761-1015), _evalUnits, _evalQUnits (1067-1102), _UnitsTrapped (1262-1282), _partialParseModifier, _partialParseUnits and _partialParseQUnits (1283-1411) into Calendar/ParseDateTimeCalendarUnits.cs and Calendar/ParseDateTimeCalendarModifiers.cs, over BL-226, BL-227 and BL-228 (inc, _CalculateDOWDelta, parseDate). Split from BL-206 (parsedatetime's Calendar.parse), which was too big for one run: parsedatetime 2.6's parse path is about 2,000 lines of Python (parsedatetime/__init__.py lines 247-1938 without evalRanges and nlp, Constants at 2244-2789, pdt_locales/base.py and en_US.py, context.py). agate 1.14.2's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes no locale and PyICU is absent, so only pdtLocale_en is ported. parsedatetime is pinned at 2.6 (the newest release agate's parsedatetime>=2.1,!=2.5 allows; PyPI sdist parsedatetime-2.6.tar.gz), licensed Apache-2.0 (LICENSE.txt, confirmed by BL-206's run); lines 74-245 of __init__.py are copied from Mark Pilgrim's Universal Feedparser and carry its copyright notice. BL-226 records both in an ADR and in Types/ParseDateTime/README.md; no other part reads the source before that lands. Calendar is one partial class, ParseDateTimeCalendar, with one file per part so the parts run in parallel. Oracle and licence: ADR-0066, ADR-0067, ADR-0004, ADR-0086. No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors). Calendar.nlp is BL-207's.

## Acceptance criteria

- [x] Unit tests pin 3 days ago, in 2 weeks, 5 minutes, next month, last friday, end of month and a modifier with nothing after it (value, context and remaining text), each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- Source read from the PyPI sdist parsedatetime-2.6.tar.gz (Apache-2.0, ADR-0092). Calendar/ParseDateTimeCalendarUnits.cs ports _convertUnitAsWords, _buildTime, _quantityToReal, _evalUnits, _evalQUnits, _UnitsTrapped, _partialParseUnits and _partialParseQUnits; Calendar/ParseDateTimeCalendarModifiers.cs ports _evalModifier and _partialParseModifier. No Python runs on a lane, so every expected value is read from the cited source lines.
- Decision (ADR-0118): _evalModifier calls self.parse, which BL-231 ports and which depends on this task. It goes through the internal ParseDateTimeCalendar.NestedParse, which raises NotImplementedError until BL-231 wires it; tests set a recording fake. BL-231's touches and criteria were widened for the wiring.
- Pinned: 3 days ago (the modifier builds -3.0 days, which PartialParseUnits takes three days back), in 2 weeks (leaves "in "), 5 minutes (leaves ""), next month (1 Aug 09:00), last friday (12 Jul 09:00), end of month (31 Jul 09:00) and next / eod alone (leave " ", source unchanged or 17:00), each with its context accuracy.
- Left out, documented in the code, because no en_US input can reach them: the StartTimeFromSourceTime branch (agate keeps it false), eod's getSource None test (eod is always a source), and line 973's weekday test (CRE_WEEKDAY matches first, case-blind). Offset-2 branches have no en_US modifier; tests add one to the calendar's own locale. time.mktime reads the TimeProvider's local zone without the isdst hint. _buildTime's timedelta rounds qty*seconds half to even to the microsecond.
- Gates: Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary reports 100% line, 100% branch, 0 failing members, worst CRAP 10. dotnet build is clean; the fast tests are green except the known BL-245 race (ParseDateTimeConstantsPatternTests rows compiling into one shared Dictionary in parallel), whose cause is now noted on BL-245. Tests touch no path, OS text or file system and use a fake TimeProvider, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b7b5c2d9 abfc4037.
- 2026-12-17: Doing -> Done. parsedatetime's _buildTime, _evalModifier and the unit, qunit and modifier partial parses are ported and pinned
