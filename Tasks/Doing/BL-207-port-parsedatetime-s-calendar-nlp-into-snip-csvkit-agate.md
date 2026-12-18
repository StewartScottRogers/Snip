---
id: BL-207
title: Port parsedatetime's Calendar.nlp into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-226, BL-227, BL-228, BL-229, BL-230, BL-231]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTimeNlp, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/ParseDateTimeNlp]
requirement: none
created: 2026-12-17
completed:
---
# BL-207 — Port parsedatetime's Calendar.nlp into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/ParseDateTimeNlp returns the tuples parsedatetime's Calendar.nlp(text, sourceTime) returns: each (datetime, context, start, end, matched text), or None.

## Context

agate's Date.cast and DateTime.cast accept a value only when nlp finds exactly one match whose matched text is the whole value. Translate Calendar.nlp from the parsedatetime release BL-206 pinned, over BL-206's Constants and Calendar.parse (its RE_NLP_* searches, the merging of adjacent date and time fragments and the ordering of results). Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [ ] Unit tests pin nlp's tuples for a whole-value date, a whole-value date and time, a date inside other text, two separate dates, and text with none (None), each citing its source line.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 5163c004 abfc4037.
