# ADR-0357 — A VIRTUAL generated column is computed when read, and a STORED one is read as the file has it

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-651)

## Context

`gencol.html` describes generated columns, and `fileformat2.html` 2.1 says that a record leaves out the VIRTUAL ones. "Observed"
below is the sqlite3 3.50.4 shell; no SQLite source is read. The pages leave open what matters to a user's file:

- When a VIRTUAL column is computed. Observed: writing a row computes every generated column, so an expression that fails keeps
  the row out under any OR. Reading computes only the columns the statement reads: with a row whose `abs(a)` overflows,
  `SELECT a` and `DELETE` work and `SELECT *` fails.
- What a STORED value that is missing, or is not what its expression gives, reads as. Observed: NULL, or the value as it is, until
  an UPDATE of the row computes it again.
- What circles do. Observed: among VIRTUAL columns, CREATE TABLE fails with `generated column loop on "b"`; one through a STORED
  column makes a table that is read and deleted from, and every INSERT and UPDATE fails, even one of no rows.
- What a STRICT table does. Observed: a VIRTUAL column's type is never checked; a STORED one's only when the table has a CHECK.
  Otherwise the wrong value is written, and `PRAGMA integrity_check` finds fault with the file.

## Decision

- **A row read from a file keeps an empty place for each VIRTUAL column** (null, never a NULL value), filled when something first
  reads it. So a file with a row whose expression fails is read, queried and written back whole. A UNIQUE index on such a column
  needs every row's value, and refuses the file, as an index's expression does already.
- **A STORED value is loaded as it is**, with its column's affinity as every value has, and computed again only when its row is written.
- **Records are written without the VIRTUAL columns.** `SqlSchemaTable.Rows` gives the values as a record holds them, so the
  writer and the comparison that decides whether to save cannot see one.
- **The order of computing is worked out once per table, with no recursion**, since a file may hold a chain of 2,000 columns.
  Each column is computed once for a row, however many others read it.
- **A STRICT table always holds a STORED column to its type.** SQLite writes the wrong type without a CHECK, and then calls its own
  file damaged. ADR-0351 refuses to load such a file, so Snip must not write one. A VIRTUAL column's type is not checked, as in SQLite.
  With a generated column in the table, the ordinary columns' types are checked first of all, before NOT NULL and any conflict (observed).
- **Date functions are refused when they reach the clock or the time zone**, with SQLite's `non-deterministic use of date() in a
  generated column`: the scope an expression runs in names the place, and the function says whether its arguments get that far.
- **Text of over a billion bytes is `string or blob too big`**, in `||` too: 20 columns that each double the last ask for that
  much with a few lines of SQL.

Rejected: computing every VIRTUAL column on loading (one failing row would refuse a file SQLite reads, and a costly expression
would be paid for even when nothing reads it), and computing a STORED value again on loading (it would change the user's data).

## Consequences

- CREATE INDEX computes the keys of the rows there are, so an expression that fails is reported there and not when the file is saved.
- `Execution/README.md`, "Known differences", lists what differs.
