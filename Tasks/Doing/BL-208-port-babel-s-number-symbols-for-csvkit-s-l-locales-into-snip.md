---
id: BL-208
title: Port Babel's number symbols for csvkit's -L locales into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Locales, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/Locales, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Values/AgateNumberLocale.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-208 — Port Babel's number symbols for csvkit's -L locales into Snip.Csvkit.Agate

## Goal

agate's Number in Snip.Csvkit.Agate takes the group and decimal symbols Babel's Locale.parse(locale).number_symbols give for any -L locale csvkit passes, and fails as Locale.parse does for an unknown or malformed one.

## Context

csvkit passes -L/--locale (default en_US) to agate.Number, which reads Babel's CLDR 'latn' group and decimal symbols. BL-202 handles en_US in Types/Values/AgateNumberLocale.cs. Confirm and record Babel's licence and pinned release first (ADR), then port Locale.parse's identifier parsing and errors (UnknownLocaleError, ValueError texts) and the CLDR number symbols as data generated into the library (BCL only; never a package). Decide in the ADR whether the data comes from Babel's locale-data or CLDR directly; it must match Babel's. Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [ ] Babel's licence and pinned release are recorded in an ADR and in Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Locales/README.md before its source is read.
- [ ] Unit tests pin Number.cast for de_DE (1.234,5), fr_FR (narrow no-break space group), en_US and an unknown locale's error text, each citing its source.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2e06b75e 3b9f7434 abfc4037.
