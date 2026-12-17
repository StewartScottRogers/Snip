---
id: BL-204
title: Port CPython's datetime.strptime into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Strptime, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/Strptime]
requirement: none
created: 2026-12-17
completed:
---
# BL-204 — Port CPython's datetime.strptime into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/Strptime parses a string with a format exactly as CPython 3.14's datetime.datetime.strptime does in the C locale, returning the datetime or raising its ValueError text.

## Context

csvkit's --date-format and --datetime-format reach agate's Date.cast and DateTime.cast, which call datetime.strptime(d, format) (csvkit never sets a locale, so LC_TIME is C). Port CPython 3.14 Lib/_strptime.py (TimeRE's directives, the C locale's LocaleTime names, %z, %f, %j, %U/%W, %G/%V/%u, the year and day defaults, the 'unconverted data remains' and 'does not match format' ValueErrors, the bad-directive errors) and the datetime construction. PSF licence is recorded already. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [ ] Unit tests pin strptime for every directive _strptime supports, the defaults for missing fields (1900-01-01), %z offsets, and the ValueError text for a mismatch, unconverted data, a bad directive and an out-of-range day, each citing its source line.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 77997aa9 abfc4037.
