# ADR-0171 — Snip.Csvkit.Sql's session keeps transactions and single statements as CPython's sqlite3 does

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-323)

## Context

csvsql and sql2csv run SQL through SQLAlchemy's `exec_driver_sql`, which hands the text to CPython's `sqlite3` cursor.
SQLite alone commits each statement as it ends. The cursor adds rules a query can see: it opens a transaction before
some statements, refuses a second statement, and counts the values given for parameters. sql2csv closes its connection
without committing, so whether a transaction is open decides whether a change reaches a database file.

CPython 3.14 is part of csvkit's oracle (ADR-0066). Its licence, the PSF License Version 2, is confirmed in ADR-0079.
`Modules/_sqlite/statement.c` and `cursor.c` were read at v3.14.0 for these rules; no code of theirs is translated. No
SQLite source is read.

## Decision

`SqlSession` follows the cursor with its default `isolation_level`:

- A statement whose first word is INSERT, UPDATE, DELETE or REPLACE opens a transaction when none is open. No other does,
  `WITH ... INSERT` included. `Commit` and `Rollback` do nothing when none is open.
- Text after the first statement's semicolon, other than white space and comments, is `You can only execute one
  statement at a time.`, and nothing runs. Text holding no statement runs nothing and returns no rows, which csvsql needs
  for the blank piece after a trailing delimiter in `--before-insert`.
- A parameter in the text is `Incorrect number of bindings supplied. ...`, not NULL as in the sqlite3 shell.
- `InsertRows` is `executemany`: one INSERT per row, so a failing row leaves the earlier ones in the open transaction.

## Consequences

- A `ROLLBACK` in csvsql's `--query` undoes the rows csvsql inserted, and a `BEGIN` there fails, as with csvkit.
- Whoever opens a database file for a session decides what to save from what was committed (BL-325, BL-326).
