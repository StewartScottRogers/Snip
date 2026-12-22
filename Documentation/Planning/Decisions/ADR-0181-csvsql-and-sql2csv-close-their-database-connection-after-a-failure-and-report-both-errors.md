# ADR-0181 — csvsql and sql2csv close their database connection after a failure and report both errors

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-333)

## Context

In csvkit a statement that Python's `sqlite3` commits by itself, a CREATE or DROP with no transaction open, is in the file
even when a later statement fails. Snip saves only when the connection closes (ADR-0179), so the run that failed must still
close it. Then two things can go wrong: the run, and the save, which Snip refuses for a file with a view, for example. SQLite
has no error like the second.

## Decision

- **`DatabaseConnection.UseThenClose` always closes.** What was committed is saved, and an open transaction is rolled back.
- **Both errors are shown.** The failed save's line, `OperationalError: cannot save database ...`, goes to standard error
  first; the run's own error stays csvkit's last line. Python's `finally` would show only the last error, but the user must know
  both why the run failed and that the file is as it was.
- **A failed save after a good run** is the run's error: exit 1, even though the rows are already printed.
- **SQLAlchemy's errors carry their full class name**, `sqlalchemy.exc.OperationalError`, which `-v` shows and csvkit's
  handler otherwise shortens.
- **A result is complete before it is printed.** The session returns every row at once, so an error part-way through a query
  prints no rows, where csvkit has printed those before it. BL-500 changes this.

## Consequences

- The tools differ from csvkit's bytes only where Snip cannot save, or where a query fails part-way through its rows.
