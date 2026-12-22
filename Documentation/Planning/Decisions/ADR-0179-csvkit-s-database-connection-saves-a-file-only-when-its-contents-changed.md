# ADR-0179 — csvkit's database connection saves a file only when its contents changed

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-326)

## Context

csvsql and sql2csv name their database by a SQLAlchemy URL. Snip holds the database in a `SqlSession` and saves a file by
replacing it whole (ADR-0174), which is refused for a file with a view, a trigger or statistics. A query must work on such a
file, so a connection saves only after a change. Missing a change loses the user's work; seeing one that is not there makes
a query fail. The session does not say whether it changed anything.

## Decision

- **A change is a difference in contents.** On opening, `SessionContents` keeps the `main` schema's objects, their SQL text
  and the references of every row; on `Close` it compares them with the session's, value by value. That is all the writer
  takes from a session, so what is equal would write an equal file. Watching statements was rejected: it must know every
  statement that writes, and an UPDATE that matches nothing or a rollback would count. Saving to memory and comparing bytes
  was rejected as slower, and it can fail on what the writer refuses. The cost is a small record per row.
- **`Close` rolls back first**, as SQLAlchemy does. So sql2csv, which never commits, keeps a CREATE TABLE and not an INSERT
  (ADR-0171), as csvkit does.
- **A database file that does not exist is created empty on opening**, as `sqlite3.connect` does, even for a query.
- **Errors are SQLAlchemy 2.1.10's, csvkit 2.2.0's or CPython 3.14's**, from their source. Another dialect's driver counts
  as not installed: csvkit's `ImportError`. The URL's password is in no message; a URL is shown with `***` as SQLAlchemy
  shows it.
- **What Snip lacks is refused, not ignored**, with `NotImplementedError`: `uri=true`, `detect_types`, AUTOCOMMIT, and engine
  options that would change output or storage (BL-491, BL-492). Options that only tune SQLAlchemy are accepted.

## Consequences

- Nothing reaches the file before `Close`, where SQLite writes at each commit. A process that is killed leaves the file as it was.
- An UPDATE that sets a value to itself does not rewrite the file.
