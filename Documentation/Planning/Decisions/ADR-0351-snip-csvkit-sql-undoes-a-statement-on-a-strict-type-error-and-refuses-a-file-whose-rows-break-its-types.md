# ADR-0351 — Snip.Csvkit.Sql undoes a statement on a STRICT type error, and refuses a file whose rows break its types

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-650)

## Context

`stricttables.html` says a value that cannot be converted to its column's type without loss is an error. "Observed" below is the
sqlite3 3.50.4 shell; no SQLite source is read. The page leaves three things open:

- What `INSERT OR IGNORE` and the other algorithms do. Observed: all of them fail with `cannot store TEXT value in INT column t.a`.
  Outside a transaction the whole statement is undone. After BEGIN the rows written before the failing one stay when nothing else in
  the statement could abort it: under FAIL, IGNORE or ROLLBACK, or in a table with no constraint. ROLLBACK leaves the transaction open.
- What a file whose rows break its schema gives. Observed, with the text changed through `PRAGMA writable_schema`: SQLite reads the
  rows as they are, and `PRAGMA integrity_check` says `non-INT value in t.a`.
- When types are checked, which decides the error, or the ON CONFLICT clause, that a row with two faults meets.

## Decision

- **A type error undoes its statement, whatever its OR**, in a transaction too, and leaves the transaction open. Rows kept from
  half a statement follow from how SQLite prepares statements and are not documented. No user of `snip csv` can see the
  difference: csvsql stops at the error and nothing is committed.
- **A file with a stored value of another type is refused**, with integrity_check's words: `cannot load table t: non-INT value in
  t.a`. The other constraints are not checked on loading (ADR-0172), but loading applies each column's affinity, which would turn
  `'12'` into 12 in the user's file at the next save. So the check is made on the value as stored, before any affinity. An integer in a REAL
  column passes: SQLite stores whole numbers so (`fileformat2.html` 2.1). A constant DEFAULT that a short record takes is checked too.
- **Types are checked where SQLite checks them**: after NOT NULL and just before the first CHECK; in a table without a CHECK, after
  the rowid's uniqueness and before the first UNIQUE index.

Rejected: keeping the rows as the shell does (it would need to know which statements SQLite can abort), and reading a file's
wrong values unconverted (every statement that writes such a row would then fail for a column it does not name).

## Consequences

- SQLite reads a few damaged files that Snip refuses.
- `Execution/README.md`, "Known differences", lists what differs.