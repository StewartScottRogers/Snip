---
id: BL-206
title: Port parsedatetime's en_US constants and Calendar.parse into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTime]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-206 — Port parsedatetime's en_US constants and Calendar.parse into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/ParseDateTime parses a string with a source time exactly as parsedatetime's Calendar(Constants(None), VERSION_CONTEXT_STYLE).parse and parseDT do, returning the value and the pdtContext (hasDate, hasTime).

## Context

agate's Date and DateTime build parsedatetime.Calendar(constants=Constants(localeID=None), version=VERSION_CONTEXT_STYLE); csvkit passes them no locale, so only parsedatetime's default en_US locale is needed (pdt_locales/en_US.py and base.py). Confirm and record parsedatetime's licence first (agate excludes 2.5; pin the release in an ADR), then translate parsedatetime/__init__.py's Constants (its regular expressions built from the locale), Calendar.parse, parseDT, _partialParseDateStr, parseDate, parseDateText, _evalModifier and the rest parse reaches, and pdtContext. Calendar.nlp is BL-207's. Without PyICU the locale is pdtLocale_en. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [x] The work was done elsewhere: BL-226 to BL-231, all in `Done`.

## Notes

- Split for size before any edit: parsedatetime 2.6 (newest release agate's parsedatetime>=2.1,!=2.5 allows; Apache-2.0 confirmed from LICENSE.txt in the PyPI sdist, lines 74-245 of __init__.py copied from Mark Pilgrim's feedparser) has a parse path of about 2,000 Python lines, too big for one run. Filed BL-226 (licence ADR, README, Constants, pdtContext, Calendar constructor), BL-227 (_evalDT and feedparser helpers), BL-228 (dates), BL-229 (times), BL-230 (units and modifiers) and BL-231 (parse and parseDT, this task's second criterion), each with its share of the criteria; BL-207 and BL-209 now depend on them instead of BL-206.

Closed by BL-928 as already done elsewhere: BL-226 to BL-231.

The criteria before that, none of them ticked:

- parsedatetime's licence and pinned release are recorded in an ADR and in Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/README.md before its source is read.
- Unit tests pin parseDT's value and context for numeric dates (2015-01-01, 1/1/2015, 01/01/15), month-name dates (Jan 1 2015, 1 January 2015), times (12:30, 3pm, 12:30:45), date and time together, a relative phrase (tomorrow, 3 days ago) and text it does not parse, each citing its source line.
- Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: cbf58d7d dd1f612a abfc4037.
- 2026-12-17: Doing -> Deferred. Split into BL-226, BL-227, BL-228, BL-229, BL-230, BL-231
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: ccab3ca4.
- 2026-12-24: Doing -> Done. No open work: done by BL-226 to BL-231 (ADR-0395, BL-928).
