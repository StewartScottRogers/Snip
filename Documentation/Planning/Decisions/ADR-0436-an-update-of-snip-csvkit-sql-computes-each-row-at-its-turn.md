# ADR-0436 — An UPDATE of Snip.Csvkit.Sql computes each row at its turn

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-866)

## Context

An UPDATE computed every row's new values before it wrote the first, so a subquery in SET never saw what the statement had written.
"Observed" is the pinned sqlite3 3.50.4 shell; no SQLite source was read. Observed: WHERE is settled for all rows first; then each row's SET is
computed and the row written. A subquery in an expression that names nothing outside itself runs once, at its first use, also when it stands
inside one that runs again, in a view or in a common table expression. Everything else is read as it is by then. `NEW` and `OLD` do not count
as outside in a trigger's UPDATE.

## Decision

- **SET is computed at each row's turn**, with triggers or without. A conflict of an earlier row is thus met before a later row's error, and a later
  row sees what IGNORE left and REPLACE removed. Undoing is unchanged: the journal takes back the whole statement but under FAIL.
- **Whether a subquery names something outside itself is found by planning it** (`SqlCorrelationCheck`): its names are looked up, in branches
  that no row takes too, and nothing is run. Noting what its first run reads, as BL-747 did, would keep a subquery whose outer name stands
  in a CASE branch not taken by the first row. When a name cannot be looked up, the subquery runs every time.
- **The results are kept in the environment** (`SqlKeptSubqueries`), so that they reach nested subqueries, views and common tables. DO UPDATE uses
  it too: SQLite runs its subqueries once for the whole INSERT (observed).
- **The rows of a view or common table are kept until a table it read changes** (`SqlTableReads`), not until any change. Otherwise an UPDATE that
  looks up each row in a view of other tables would run the view for every row, where it ran once before.

## Consequences

- An UPDATE with a subquery that names nothing outside itself is faster, as it ran for every row; the others take as long as before.
- A view or common table over the updated table runs again for every row, as what it gives has changed.
- Where SQLite's planner copies rows once (an automatic index, some grouped subqueries in a join), it reads them as they were; Snip has no such
  planner. `Execution/README.md` lists it.
