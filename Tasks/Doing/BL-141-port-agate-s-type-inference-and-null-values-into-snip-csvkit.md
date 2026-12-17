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

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 81171279 efd1c609 abfc4037.
