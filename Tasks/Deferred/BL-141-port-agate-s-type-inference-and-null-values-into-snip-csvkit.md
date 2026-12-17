---
id: BL-141
title: Port agate's type inference and null values into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-140]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types]
requirement: none
created: 2026-12-17
completed:
---
# BL-141 — Port agate's type inference and null values into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate infers each column's type (Boolean, Number, Date, DateTime, TimeDelta, Text) and converts null values exactly as agate 1.14.2's TypeTester and data types do under csvkit's options.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Covers agate/type_tester.py and agate/data_types/, and csvkit's get_column_types in csvkit/cli.py: --blanks, --null-value, --date-format, --datetime-format, --no-leading-zeroes, -L/--locale (en_US number parsing), -I/--no-inference (every column Text). Lands in the Types/ folders only, beside BL-140's Csv/.

## Acceptance criteria

- [ ] Unit tests pin the inferred type for a column of each kind, a mixed column falling back to Text, and the default null values "", na, n/a, none, null and . (case-insensitive) becoming null.
- [ ] Unit tests pin --blanks, --null-value, --date-format, --datetime-format, --no-leading-zeroes and en_US grouped numbers (1,234.5) as csvkit passes them to agate.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- 2026-12-17 (lane 7): Too big for one run, split before any code. agate 1.14.2's types sit on four more libraries (pyproject.toml: Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5, pytimeparse>=1.1.5) plus CPython's _strptime and decimal grammar: Date and DateTime parse through parsedatetime's Calendar.nlp/parseDT and fall back to isodate.parse_datetime, TimeDelta through pytimeparse.parse, --date-format/--datetime-format through datetime.strptime, Number through Decimal with Babel's locale symbols. Filed BL-188 (Python values, Boolean, Number en_US, Text, null values), BL-189 (pytimeparse), BL-190 (strptime), BL-191 (isodate), BL-192 (parsedatetime parse/parseDT), BL-193 (parsedatetime nlp), BL-194 (Babel -L locales) and BL-195 (Date, DateTime, TimeDelta, TypeTester, csvkit get_column_types; this task's criteria). Each part has its own Types/<Part> folder so BL-189..BL-192 and BL-194 can run in parallel once BL-188 lands; each records a new licence in an ADR and a README.md in its own folder rather than the shared CLAUDE.md. BL-149..BL-154 now depend on BL-195 instead of this task.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 81171279 efd1c609 abfc4037.
- 2026-12-17: Doing -> Deferred. Split into BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195
