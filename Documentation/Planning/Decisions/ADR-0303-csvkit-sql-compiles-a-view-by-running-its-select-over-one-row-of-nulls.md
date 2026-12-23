# ADR-0303 — Snip.Csvkit.Sql compiles a view by running its SELECT over one row of NULLs

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-502)

## Context

SQLAlchemy 2.1.10's `has_table` asks SQLite for `PRAGMA table_info`, which lists a view's columns too. SQLite compiles the
view's SELECT for it, and also when a statement tries to write to the view: a view that reads a missing table or itself is
that error, while one whose SELECT would fail only on a row (`abs()` of the smallest integer) is not. The Sql library has no
compile step apart from running: it looks up the names of a subquery inside an expression when a row first reaches it. Until
now a write to a view ran the view's whole SELECT, which reads every row of a file that may be untrusted.

## Decision

- **`SqlSelectEnvironment.ChecksNamesOnly` runs a SELECT for its errors alone.** Every core has one row of NULLs in place of
  its tables' rows. Its ON and WHERE conditions are evaluated, and leave nothing out, so subqueries in them and in the result
  columns are looked up. The time taken does not grow with a join's rows.
- **`SqlTablesAndViews.RequireCompiles` uses it** after ADR-0182's check, for `SqlSession.HasTableOrView`, `InsertRows` and
  every statement that writes to a view.
- **A column count that differs from a view's column list is no error there**, as observed from the sqlite3 3.50.4 shell.

Rejected: running the view (wrong for an error only a row raises, and unbounded work), and tables with no rows (a missing
table named only in a subquery would go unseen).

## Consequences

- An error a constant raises is still reported where SQLite compiles the view, and an unknown name in a subquery of a CASE
  branch NULLs do not reach, or behind HAVING, is not. Either way the write to the view is refused; only the message differs.
