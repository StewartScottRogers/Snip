# ADR-0299 — Snip.Csvkit.Sqlite keeps triggers it did not have to run, and ANALYZE's statistics, when it saves

- **Status:** Accepted; ADR-0311 moves the triggers into the session and their check from the save to the statement
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-473)

## Context

ADR-0174 refuses to save any database with a trigger or a `sqlite_stat` table, so `csvsql --db file.db --insert` fails on a
database that ANALYZE has run on. The session holds neither and runs no trigger. "Observed" is the sqlite3 3.50.4 shell.

## Decision

- **Both are kept beside the session** (`SqliteKeptObjects`) and written back: a trigger's schema row as it was, a statistics
  table's rows with their rowids and values. They come last in `sqlite_schema`, triggers after everything they are on.
- **A table with a trigger that a statement has written to is refused**, before anything is written, whatever event the
  trigger is for. What counts is that a row was written, not that the rows now differ: an INSERT deleted again runs triggers
  too. An UPDATE that matches no row runs none (observed) and is no write.
- **A DROP takes what SQLite's takes** (observed): a table or view its triggers, a table the statistics whose `tbl` is exactly its
  name, an index those whose `idx` is. An object made again under the name gets none back. An emptied `sqlite_stat1` stays.
  `DatabaseConnection.Close` therefore saves after such a DROP even when the session's contents are what they were.
- **Statistics of a changed table are kept as they are**, as SQLite does until the next ANALYZE.
- **A trigger's name clashes with nothing the session can make.** Observed: a table, view or index may have a trigger's name.
  The name that can clash is that of a view the session could not load; such a file is still refused.
- **The file is untrusted.** A trigger is kept only when its text is one `CREATE TRIGGER name ... ON table ... END` whose name and
  table are its row's, on a table or view the session holds; otherwise the wrong table would be watched. Its body is not
  parsed. A statistics table is kept only with SQLite's own text and a sound b-tree. Anything else stays in `NotLoaded`: it can be read
  past, as before, and a save is refused.
- **`DiskSqliteFileStore` asks `SideEffectGate` before every change** (ADR-0213), behind ADR-0183's store, whose message the MCP
  server's caller still gets.

## Consequences

- A write that was rolled back also counts, so a save can be refused that need not be. The file is then as it was.
- A write to a table with a trigger that leaves the same rows, with no other change, saves nothing and reports nothing, as
  before; and `DROP TRIGGER IF EXISTS` does nothing, as the session knows of no trigger (BL-739).
- A trigger SQLite would call malformed only for its body is written back as it was, and SQLite still refuses the file.
