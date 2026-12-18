---
id: BL-209
title: Port agate's Date, DateTime, TimeDelta and TypeTester and csvkit's get_column_types into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202, BL-203, BL-204, BL-205, BL-226, BL-227, BL-228, BL-229, BL-230, BL-231, BL-207]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/Inference]
requirement: none
created: 2026-12-17
completed:
---
# BL-209 — Port agate's Date, DateTime, TimeDelta and TypeTester and csvkit's get_column_types into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate infers each column's type (Boolean, Number, Date, DateTime, TimeDelta, Text) and converts null values exactly as agate 1.14.2's TypeTester and data types do under csvkit's options.

## Context

The last part of BL-141. Ports agate/data_types/date.py, date_time.py and time_delta.py over BL-203 (pytimeparse), BL-204 (strptime), BL-205 (isodate), BL-206 and BL-207 (parsedatetime), agate/type_tester.py (TypeTester.run: hypotheses removed per row, limit, force, preference order) and csvkit/cli.py's get_column_types (2.2.0, lines 352-389): --blanks, --null-value, --date-format, --datetime-format, --no-leading-zeroes, -L/--locale, -I/--no-inference (every column Text), --out-quoting 2 (Number then Text), and the Number insertion point that depends on --date-format and --datetime-format. DateTime's source time is today at midnight: inject TimeProvider. -L locales other than en_US are BL-208's. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [ ] Unit tests pin the inferred type for a column of each kind, a mixed column falling back to Text, and the default null values "", na, n/a, none, null and . (case-insensitive) becoming null.
- [ ] Unit tests pin --blanks, --null-value, --date-format, --datetime-format, --no-leading-zeroes and en_US grouped numbers (1,234.5) as csvkit passes them to agate.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 81171279 efd1c609 abfc4037.
