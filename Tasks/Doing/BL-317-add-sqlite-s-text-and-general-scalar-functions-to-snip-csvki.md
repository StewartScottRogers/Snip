---
id: BL-317
title: Add SQLite's text and general scalar functions to Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Scalar]
model: sonnet
requirement: none
created: 2026-12-18
completed:
---
# BL-317 — Add SQLite's text and general scalar functions to Snip.Csvkit.Sql

## Goal

One file per function in Functions/Scalar: length, lower, upper, substr/substring, replace, trim/ltrim/rtrim, instr, hex, unhex, quote, char, unicode, coalesce, ifnull, nullif, iif, typeof, zeroblob, printf/format, like, glob, concat, concat_ws, scalar min/max, random, randomblob, sign.

## Context

Source: sqlite.org lang_corefunc. Each file registers itself through the registry from BL-338. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] A unit test per function pins its documented examples and NULL and wrong-type behaviour, each citing lang_corefunc.
- [ ] `printf`/`format` pins the documented conversions (%d %s %f %g %q %Q %w %x %c %%).
- [ ] Wrong argument count raises SqlException `wrong number of arguments to function name()`.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

sign() was delivered by BL-318 (Functions/Numeric/SignFunction.cs, registered); do not register it again here, as SqlFunctionRegistry throws on a duplicate name and count.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 7d8a4598 843b2678 cbe7ca1f f8e0fa2e.
