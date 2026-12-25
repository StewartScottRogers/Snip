# ADR-0172 — Snip.Csvkit.Sqlite reads a database file whole or refuses it

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-324)

## Context

`sql2csv --db sqlite:///file.db` and `csvsql --db` need a database file's tables in a `SqlSession` (ADR-0153). The file is
untrusted: a crafted one can hold cycles, lengths of any 64-bit value and any SQL text. SQLite reads pages as a query
needs them and so often answers from a damaged file. Snip loads the whole file first, and BL-325 will write it back
whole, so damage it passed over would be lost or written on. The Sql library is also a subset of SQLite.

## Decision

- **Whole or not at all.** `SqliteDatabaseReader.Read` returns a session only once everything has loaded. Any part of a
  page missing, a page used twice, cells larger than their page, rowids out of order or text not in the file's encoding
  refuses the file, even where the sqlite3 3.50.4 shell reads on. SQLite's own message is used where it has one.
- **WAL is refused** when either header version is 2, though SQLite opens such a file: committed pages may be in a `-wal`
  file that the reader's stream does not hold.
- **UTF-8 and both UTF-16 encodings are read**; the BCL decodes them.
- **Schema text runs only as the plain CREATE TABLE or CREATE INDEX its row names**, and only when its expressions nest
  at most 400 tokens: the parser overflowed a 1 MB stack at 500 to 700 (measured).
- **A table or index the session cannot hold refuses the file**, since a query could not tell that it was missing. Views,
  triggers and `sqlite_stat` tables hold no rows of their own that a user stored, so they are returned in `NotLoaded` for
  the caller to act on, and the rest is read.
- **Index b-trees are not read.** Every index can be rebuilt from its table's rows.
- **Rows are loaded without checking a constraint** (BL-458), as SQLite checks NOT NULL, CHECK, UNIQUE and PRIMARY KEY only
  on writing: rows that break them are read (observed, 3.50.4 shell). No CHECK is evaluated, so an untrusted one can neither
  fail nor stall a read. `SqlSession.LoadStoredRows` is the one way past the checks. It is internal and visible to this
  library alone; every statement of SQL text, and `InsertRows`, still checks. Indexes are made before the rows, as CREATE
  UNIQUE INDEX refuses rows that repeat a key.
- **A value a record leaves out is its column's DEFAULT only when that is a constant**, else NULL (observed). ALTER TABLE ADD
  COLUMN refuses any other DEFAULT, so only a crafted file has one, and it is not evaluated.

## Consequences

- A database with a virtual table cannot be read. One with a STRICT table is read since BL-650, and its rows' types are checked
  (ADR-0351); one with generated columns since BL-651 (ADR-0357); one with a WITHOUT ROWID table since BL-652, and its keys'
  order is checked (ADR-0364).
- Two rows of one unique key are both read, and the key stays taken until both are gone. SQLite trusts a unique index and
  NOT NULL when it plans a query, so there `WHERE key = 1` finds one of the two rows and `IS NULL` on a NOT NULL column finds
  none; here every row is tested. `OR REPLACE` deletes and an upsert updates only one of them.
- **Which one is Snip's own choice:** the largest rowid, or the later row of a WITHOUT ROWID table (BL-951). SQLite takes the first
  equal key that its search of the index meets. On an index of one page that is a binary search from the middle, right for all
  180 layouts tried with 3.49.1 and 3.53.4, so the keys of other rows decide: of two equal rows it takes the smaller rowid when
  they are alone and the larger with one larger key after them, as in the 3.50.4 shell BL-726 used. Over several pages it
  depends on where the pages part (observed: the one-page rule then fails). An UPDATE whose search meets the row it changes finds no other one.
  Snip does not read index pages, and a rule for one page would need every key of the index, so none is followed.
- An UPDATE, and an upsert's DO UPDATE, is held to a unique key only when it sets a column the key depends on, the rowid, or a
  column of a WITHOUT ROWID table's PRIMARY KEY, whether or not the value differs (observed: 3.50.4 for a plain key, 3.53.4 for
  the rest). A key depends on the columns of its terms, of its expressions and of its partial index's WHERE, and on those a
  generated column among them is computed from. Checking the others deleted another row under `OR REPLACE` without a message
  (BL-946). That holds too when writing the row corrects a STORED value of the key the file had wrong (observed, 3.49.1 and 3.53.4).
- NOT NULL of an ordinary column is checked by an UPDATE only when it sets the column, a CHECK only when it sets a column the
  condition depends on or the rowid it reads; NOT NULL of a generated column always (observed, 3.49.1 and 3.53.4, BL-951).
  Checking the others gave a NULL its DEFAULT under `OR REPLACE` and then deleted the row that had that key.
- No expression of an index is evaluated on reading (BL-725). The first statement that compares a key of a UNIQUE index
  computes every row's; a SELECT, a DELETE, an INSERT of a NULL key and an UPDATE not held to the key compare none. While an expression fails for a stored
  row, its key is not known, as index b-trees are not read, so a statement that compares keys fails with that error, `OR
  IGNORE` and `OR REPLACE` too, and so does a save, which leaves the file as it was. SQLite has the row's key in its index.
  Deleting the row ends this.
- The writer (BL-325) must refuse or keep what `NotLoaded` lists.
- Since BL-473 (ADR-0299) `NotLoaded` holds only the triggers and `sqlite_stat` tables that are damaged; the others are kept for
  the writer.
- Since BL-459 (ADR-0182) views are loaded too; `NotLoaded` keeps those the session cannot hold, and a query on one fails
  with `no such table`.
