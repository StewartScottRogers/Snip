---
id: BL-342
title: Evaluate SQL expressions over SqlValue
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-339, BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Evaluation]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-342 — Evaluate SQL expressions over SqlValue

## Goal

Evaluation/ evaluates every expression node: arithmetic, comparison with affinity and collation, three-valued logic, CASE, CAST, BETWEEN, IN, LIKE, GLOB, IS, concatenation and function dispatch through the registry.

## Context

Source: sqlite.org lang_expr, datatype3 and lang_corefunc (LIKE/GLOB). Subquery nodes call an evaluator callback supplied by the executor, so this task has no dependency on execution. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin integer overflow to real, integer division and `%` by zero giving NULL, `||`, bitwise operators and unary operators, each citing the lang_expr section.
- [ ] Unit tests pin NULL propagation and three-valued AND, OR, NOT, IN and BETWEEN.
- [ ] Unit tests pin CAST to every affinity and LIKE (case-insensitive ASCII, ESCAPE) and GLOB.
- [ ] A call to an unregistered function raises SqlException `no such function: name`.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. System.Numerics for checked 64-bit overflow (Math.BigMul / checked arithmetic); System.Globalization.CultureInfo.InvariantCulture for number text.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 6b1c15c2 db6d72e9 42c68a88 07224f7e f8e0fa2e.
