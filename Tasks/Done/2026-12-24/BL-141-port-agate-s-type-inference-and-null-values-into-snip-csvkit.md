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
completed: 2026-12-24
---
# BL-141 — Port agate's type inference and null values into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate infers each column's type (Boolean, Number, Date, DateTime, TimeDelta, Text) and converts null values exactly as agate 1.14.2's TypeTester and data types do under csvkit's options.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Covers agate/type_tester.py and agate/data_types/, and csvkit's get_column_types in csvkit/cli.py: --blanks, --null-value, --date-format, --datetime-format, --no-leading-zeroes, -L/--locale (en_US number parsing), -I/--no-inference (every column Text). Lands in the Types/ folders only, beside BL-140's Csv/.

## Acceptance criteria

- [x] The work was done elsewhere: BL-202 to BL-205 and BL-207 to BL-209, and BL-226 to BL-231 for BL-206, all in `Done`.

## Notes

- 2026-12-17 (lane 7): Too big for one run, split before any code. agate 1.14.2's types sit on four more libraries (pyproject.toml: Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5, pytimeparse>=1.1.5) plus CPython's _strptime and decimal grammar: Date and DateTime parse through parsedatetime's Calendar.nlp/parseDT and fall back to isodate.parse_datetime, TimeDelta through pytimeparse.parse, --date-format/--datetime-format through datetime.strptime, Number through Decimal with Babel's locale symbols. Filed BL-202 (Python values, Boolean, Number en_US, Text, null values), BL-203 (pytimeparse), BL-204 (strptime), BL-205 (isodate), BL-206 (parsedatetime parse/parseDT), BL-207 (parsedatetime nlp), BL-208 (Babel -L locales) and BL-209 (Date, DateTime, TimeDelta, TypeTester, csvkit get_column_types; this task's criteria). Each part has its own Types/<Part> folder so BL-203..BL-206 and BL-208 can run in parallel once BL-202 lands; each records a new licence in an ADR and a README.md in its own folder rather than the shared CLAUDE.md. BL-149..BL-154 now depend on BL-209 instead of this task.

Closed by BL-928 as already done elsewhere: BL-202 to BL-205 and BL-207 to BL-209, and BL-226 to BL-231 for BL-206.

The criteria before that, none of them ticked:

- Unit tests pin the inferred type for a column of each kind, a mixed column falling back to Text, and the default null values "", na, n/a, none, null and . (case-insensitive) becoming null.
- Unit tests pin --blanks, --null-value, --date-format, --datetime-format, --no-leading-zeroes and en_US grouped numbers (1,234.5) as csvkit passes them to agate.
- Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 81171279 efd1c609 abfc4037.
- 2026-12-17: Doing -> Deferred. Split into BL-202, BL-203, BL-204, BL-205, BL-206, BL-207, BL-208, BL-209
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 4ad9452e.
- 2026-12-24: Doing -> Done. No open work: done by BL-202 to BL-205 and BL-207 to BL-209, and BL-226 to BL-231 for BL-206 (ADR-0395, BL-928).
