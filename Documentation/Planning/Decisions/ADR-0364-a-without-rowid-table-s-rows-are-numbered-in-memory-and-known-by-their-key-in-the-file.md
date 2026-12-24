# ADR-0364 — A WITHOUT ROWID table's rows are numbered in memory and known by their key in the file

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-652)

## Context

`withoutrowid.html` describes these tables, and `fileformat2.html` 2.4 to 2.5.1 how a file holds them: the table is the index b-tree of
its PRIMARY KEY, whose records have the key's columns first, whatever their order in the table, each once, then the others. A value put in
the wrong place gives no error, only wrong data. "Observed" below is the sqlite3 3.50.4 shell; no SQLite source is read. The pages leave
open:

- Which columns repeat. Observed: a column is dropped where an earlier term of the key has it under the same collation. Under another
  collation it is stored again, so `PRIMARY KEY(a COLLATE NOCASE, a)` holds `a` twice.
- What an index's entry ends with. Observed: the key's terms it has not under the same collation. A DESC one is backwards in an index of
  CREATE INDEX, and forwards in a UNIQUE constraint's. `PRAGMA index_xinfo` shows it, scans go by it and `integrity_check` holds a file to it.
- When the key is checked. Observed: as one of the UNIQUE constraints, by its place among them. INTEGER PRIMARY KEY is made after the rest.
- What the key's index is called. Observed: it has a number among the `sqlite_autoindex_t_N`, and `sqlite_schema` does not list it.
- How short a cell may be. Observed: `integrity_check` counts 4 bytes for a record of one NULL, 0, 1 or empty value, which has 3.

## Decision

- **In memory the rows are numbered as they come**, and the number stands where a rowid table has the rowid, so the undo journal, the UNIQUE
  indexes and the row writer serve both kinds. The rows are kept sorted by the key. The number is in no result, name or file.
- **The key is an ordinary UNIQUE index of the table** (`SqlPrimaryKey`), left out of the schema's list.
- **One property gives the order of a record** (`SqlTable.RecordColumns`), and loading, saving and the comparison that decides whether to
  save all go by it. An index's entry is its whole record, with a collation and direction for each value.
- **The reader refuses what the key cannot tell apart**: records out of the key's order, equal or shorter than the key, NULL in a key, a
  column with two values, and keys that are one once the columns' affinities are applied. An ordinary table's rows out of rowid order are
  refused already (ADR-0172).
- **In a file with such a table every index's b-tree is walked**, only so that its pages are taken. The two are of one kind of page, so a
  damaged file could give an index's entries for a table's rows. In other files an index's pages stay unread, as they cannot be taken for
  a table's, and a file with only a damaged index is still read.
- **An UPDATE finds a row again by its key**, as it does by the rowid: `UPDATE OR REPLACE t SET a = a + 1` over 1, 2, 3 moves the first row
  onto the second, then changes the moved row, and one row is left, in both kinds of table (observed).
- **An upsert's target that fits two indexes means the one checked first**, in every table (observed).

Rejected: keeping the rows by key alone, with no number (every part that names a row by rowid would need a second form), and reading a file
whose keys are out of order by sorting it (SQLite's own lookups in it miss rows, so what it holds is in doubt).

## Consequences

- SQLite may go through the rows by another index than the key's in an UPDATE or DELETE. Here it is always the key's.
- `Execution/README.md`, "Known differences", lists what differs.
