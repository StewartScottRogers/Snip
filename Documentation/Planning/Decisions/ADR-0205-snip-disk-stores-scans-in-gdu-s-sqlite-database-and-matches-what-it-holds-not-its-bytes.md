# ADR-0205 — snip disk stores scans in gdu's SQLite database, and matches what it holds, not its bytes

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-278)

## Context

`gdu --db FILE` stores a scan and `-r` lists it back later. A name ending in `.badger` is a BadgerDB directory, any other
an SQLite file. gdu takes both from Go packages; Snip takes no package, so it reads and writes the format itself. gdu's own
file is not the same from run to run: its parallel scan numbers the rows in the order it meets them.

`Snip.Csvkit.Sqlite` already reads and writes SQLite files, but into a `SqlSession` of csvkit's SQL library, and one
upstream never references another (ADR-0004).

## Decision

- **Behaviour, not bytes.** Snip's database has gdu's tables, index, statements, metadata and format version, so gdu 6.0.0
  reads what Snip wrote and Snip what gdu wrote, with the same listing. Row ids, page numbers and header counters may differ.
- **SQLite only for now.** `--db x.badger` still answers "not yet ported" (exit 2), after the checks of the options and of a
  missing database. So does `--db` in the terminal UI, where deleting and rescanning must also change the database.
- **Its own small reader and writer**, in `Snip.Gdu.Storage`: whole tables of integers and text, no SQL. Sharing the b-tree
  code with csvkit's is a refactoring of both ports, filed as its own task.
- **Replaced by a rename.** gdu writes in place without a journal on disk. Snip writes a new file beside the database and
  renames it over the old one, so a killed run leaves a readable database that says it is incomplete.
- **The run shows what it stored.** gdu lists a `--db` scan from the database, so link targets and a directory's own share of
  its disk usage are the database's. Snip builds the tree it prints from the same rows.
- **A database that cannot be written after the scan began is not an error**, as in gdu, which only logs it.
- **Only gdu's databases are replaced.** As gdu does, Snip refuses a path holding anything else and leaves it alone.

## Known differences from gdu

- A database whose `items` table is not gdu's is reported as malformed or as holding no analysis, not with SQLite's
  `no such column`. `-r` changes only an empty file; gdu also adds a missing table or index to a database it opens.
- A database in WAL mode, which gdu never makes, is read without its `-wal` file.

## Consequences

- An MCP call can create or replace a gdu database, as it can write a file with `-o`. ADR-0183 covers csvsql and sql2csv
  only; BL-501 decides for the other commands and names this one.
- A tree is held in memory whole while it is stored or loaded, where gdu reads each directory when it is needed.
