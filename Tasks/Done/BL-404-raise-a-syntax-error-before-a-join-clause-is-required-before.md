---
id: BL-404
title: Raise a syntax error before 'a JOIN clause is required before ON/USING' when the next token cannot follow the FROM clause
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-403]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select/SqlFromClauseParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Select/SqlFromClauseParserTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-404 — Raise a syntax error before 'a JOIN clause is required before ON/USING' when the next token cannot follow the FROM clause

## Goal

An ON or USING after the first FROM source with no join gives SQLite 3.50.4's syntax error at the next token when that token cannot follow the FROM clause, and `a JOIN clause is required before ON` (or `USING`) only when it can.

## Context

`SqlFromClauseParser.RefuseConstraintWithoutJoin` throws `a JOIN clause is required before ON/USING` as soon as the ON expression or USING list is read. SQLite raises that error only once the clause is reduced, so a token that cannot follow the clause is its syntax error first. Observed with the pinned sqlite3 3.50.4 shell (2026-12-18, BL-403):

- `SELECT * FROM u ON a b` gives `near "b": syntax error`; `SELECT * FROM u ON a WHERE 1` gives `a JOIN clause is required before ON`.
- `SELECT * FROM u USING (b) x` gives `near "x": syntax error`.
- `UPDATE t SET a = 1 FROM u ON 1 x` gives `near "x": syntax error`.
- `INSERT INTO t SELECT a, b FROM u ON CONFLICT DO NOTHING` gives `near "DO": syntax error` (the documented INSERT ... SELECT upsert ambiguity, `lang_upsert.html` section 2.2); snip gives `a JOIN clause is required before ON`.

Measure the set of tokens that may follow the clause (WHERE, GROUP, HAVING, WINDOW, ORDER, LIMIT, compound operators, `)`, `;`, end of input, RETURNING, ON for upserts, ...) against the shell before pinning it.

## Acceptance criteria

- [x] `SqlFromClauseParserTests` pin the four rows above, marked observed, and pass.
- [x] `Snip.Csvkit.Sql.UnitLibrary` stays at 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build` is clean.

## Notes

Filed by BL-403.

Measured with the pinned sqlite3 3.50.4 shell over all 147 keywords and the symbols after `ON 1` and `USING (b)` in seven contexts (plain SELECT, UPDATE FROM, INSERT ... SELECT, parenthesized join, subquery, CTE, DELETE subquery). The set that can follow is context dependent; `SqlFromClauseParser.TokensThatCanFollow` is their union (join words and `,`, WHERE, GROUP, HAVING, ORDER, LIMIT, UNION, INTERSECT, EXCEPT, RETURNING, ON, `)`, `;`, end of input). WINDOW is left out: SQLite takes it as a keyword only before `name AS`, and the subset refuses that clause at WINDOW anyway. 31 rows pinned, every one observed. The per-statement differences are filed as BL-407. Coverage 100% line and branch, worst CRAP 10; solution build clean; 1635 tests pass.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: b6867f85 b4460a58.
- 2026-12-18: Doing -> Done. An ON or USING with no join is SQLite's syntax error at the next token unless that token can follow the FROM clause (31 observed rows)
