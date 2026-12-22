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
completed: 2026-12-18
---
# BL-317 — Add SQLite's text and general scalar functions to Snip.Csvkit.Sql

## Goal

One file per function in Functions/Scalar: length, lower, upper, substr/substring, replace, trim/ltrim/rtrim, instr, hex, unhex, quote, char, unicode, coalesce, ifnull, nullif, iif, typeof, zeroblob, printf/format, like, glob, concat, concat_ws, scalar min/max, random, randomblob, sign.

## Context

Source: sqlite.org lang_corefunc. Each file registers itself through the registry from BL-338. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] A unit test per function pins its documented examples and NULL and wrong-type behaviour, each citing lang_corefunc.
- [x] `printf`/`format` pins the documented conversions (%d %s %f %g %q %Q %w %x %c %%).
- [x] Wrong argument count raises SqlException `wrong number of arguments to function name()`.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

sign() was delivered by BL-318 (Functions/Numeric/SignFunction.cs, registered); do not register it again here, as SqlFunctionRegistry throws on a duplicate name and count.

Delivered: one file per function in Functions/Scalar (length, lower, upper, substr/substring, replace, trim/ltrim/rtrim, instr, hex, unhex, quote, char, unicode, coalesce, ifnull, nullif, iif/if, typeof, zeroblob, printf/format in Functions/Scalar/Printf, like, glob, concat, concat_ws, scalar min/max, random, randomblob). Every non-documented row was observed from the pinned sqlite3 3.50.4 shell. Tests run SQL through the expression evaluator with SqlFunctionRegistry.BuiltIn (Functions/Scalar/ScalarCalls), so each row also shows the function registers itself and every wrong-count row goes through the evaluator's message.

random() and randomblob() take a byte source (RandomNumberGenerator.Fill when registered): tests pin the type, the length rules and distinct values through the registry, and exact output through a given source.

Known limits, each documented on its type: functions taking any count (coalesce, iif, concat, concat_ws, min, max) check their least count themselves, so the message names the function in lower case where SQLite echoes the name as written, and only when the call is evaluated; coalesce and iif see evaluated arguments, so they do not short-circuit; scalar min/max compare with BINARY (the registry passes no collation); surrogate code points and bytes cut from a character read as U+FFFD; printf %!-flag and quote() digits past the 17th are exact where SQLite's can differ in the last place (ADR-0167, added outside touches with its README row; no task in Doing touches either).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 7d8a4598 843b2678 cbe7ca1f f8e0fa2e.
- 2026-12-18: Doing -> Done. SQLite's 34 text and general scalar functions, printf/format included, evaluate as sqlite3 3.50.4 does in Snip.Csvkit.Sql
- 2026-12-18: Correction to the line above: 32 function names (28 functions and 4 aliases), not 34.
