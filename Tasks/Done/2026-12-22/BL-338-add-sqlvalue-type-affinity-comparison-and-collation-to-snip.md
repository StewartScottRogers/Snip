---
id: BL-338
title: Add SqlValue, type affinity, comparison and collation to Snip.Csvkit.Sql
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-337]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Storage, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Storage, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Registry, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Registry]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-338 — Add SqlValue, type affinity, comparison and collation to Snip.Csvkit.Sql

## Goal

Storage/ holds SqlValue (NULL, INTEGER, REAL, TEXT, BLOB), SQLite's type affinity rules, comparison and sorting order and the BINARY, NOCASE and RTRIM collations; Functions/Registry holds the self-registering function interfaces.

## Context

Everything above the lexer works on SqlValue. Source: sqlite.org datatype3 (Datatypes In SQLite: storage classes, affinity name rules, comparison, sorting, collating sequences) at the release in the project CLAUDE.md. The registry gives scalar and aggregate functions one file each that register themselves, so the function tasks (text, numeric, date) run in parallel. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin the affinity of a declared type name by the five rules, the conversion applied on storing in each affinity, and the cross-class comparison order NULL < numbers < text < blob, each citing the datatype3 section.
- [x] Unit tests pin BINARY, NOCASE and RTRIM and an unknown collation's error text.
- [x] An IScalarFunction and IAggregateFunction interface and a registry that finds implementations by name and argument count exist, with a test that a function in its own file is found without editing a central list.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. Integers are long, reals double, text string (UTF-8 semantics for length in characters), blobs byte[]. Use System.Reflection or a source-listed table only if it keeps one-file-per-function; prefer a static self-registration the tests can reach.

- 2026-12-18 (BL-338): Observed rows come from the real sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, run from the scratchpad, not pinned or committed), which settled what datatype3.html leaves open: REAL to TEXT is 15 significant digits (3.53.2 differs: 17 digits on failure to round-trip), a whole REAL becomes INTEGER only strictly inside (-2^63, 2^63), NOCASE stops at a shared U+0000 then compares lengths, and the unknown collation error is `no such collation sequence: <name as written>`. Registration by [ModuleInitializer] is ADR-0160. Also edited the library and tests CLAUDE.md (no task in Doing touches them) and the ADR index (shared list file).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: a7931586 84e6ade6 e1ccc08e f8e0fa2e.
- 2026-12-18: Doing -> Done. Snip.Csvkit.Sql Storage pins SQLite 3.50.4's affinity, storing conversions, sort order and BINARY/NOCASE/RTRIM collations; Functions/Registry finds self-registering functions; 211 new tests, 100% line and branch coverage
