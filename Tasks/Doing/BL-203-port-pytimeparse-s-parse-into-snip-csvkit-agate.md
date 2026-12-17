---
id: BL-203
title: Port pytimeparse's parse into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/TimeParse, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/TimeParse]
requirement: none
created: 2026-12-17
completed:
---
# BL-203 — Port pytimeparse's parse into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/TimeParse returns the seconds pytimeparse's parse(string) returns (an int, a float or None) for every format it accepts.

## Context

agate's TimeDelta.cast (agate/data_types/time_delta.py) calls pytimeparse.parse and builds a timedelta from its seconds. Confirm and record pytimeparse's licence first, pin its release in an ADR, then translate pytimeparse/timeparse.py (its regular expressions, the MULTIPLIERS table, the sign handling and the integer-or-float result). .NET's Regex stands in for Python's re: check each pattern's semantics that differ (\d and \s are Unicode in both; anchors and named groups). Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [ ] pytimeparse's licence and pinned release are recorded in an ADR and in Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/TimeParse/README.md before its source is read.
- [ ] Unit tests pin parse for each of pytimeparse's formats (e.g. 1:24, 1:24:30, 32m, 1h, 4 days 5 hours, 1.2 minutes, 5hr34m56s, a leading - and +), the int-or-float result, and None for text it does not match, each citing its source line.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: a7db43bd 5739df4a abfc4037.
