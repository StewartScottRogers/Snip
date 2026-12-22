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

## Consequences

- A database with a STRICT, WITHOUT ROWID, virtual or generated-column table cannot be read until the Sql library runs it
  (BL-418), and one row that breaks a CHECK keeps its file from being read.
- The writer (BL-325) must refuse or keep what `NotLoaded` lists.
- Since BL-459 (ADR-0182) views are loaded too; `NotLoaded` keeps those the session cannot hold, and a query on one fails
  with `no such table`.
