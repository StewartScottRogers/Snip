---
id: BL-651
title: Run SQLite generated columns in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Evaluation, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Documentation/Planning/Decisions/ADR-0357-a-virtual-generated-column-is-computed-when-read-and-a-stored-one-is-read-as-the-file-has-it.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-651 — Run SQLite generated columns in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` runs tables with VIRTUAL and STORED generated columns as SQLite 3.50.4 does, and a database file that holds one loads and is written back.

## Context

Part of BL-418, which landed upsert, RETURNING and UPDATE FROM and was split for size. Licence and oracle as BL-418: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements" and "Known differences". Page: sqlite.org `gencol.html`. `SqlTableBuilder` and `SqlColumnConstraintText` refuse them with `generated columns are not supported yet`. Observed already: `must have at least one non-generated column`. They touch INSERT's column list and value count, SET, `excluded`, RETURNING, CHECK, indexes and `SELECT *`. In a file a VIRTUAL column is not in the record at all, so `Snip.Csvkit.Sqlite`'s reader and writer must know which columns are stored.

## Acceptance criteria

- [x] Unit tests pin generated columns, VIRTUAL and STORED: creation errors, values after INSERT, UPDATE and upsert, writes to one refused, and use in CHECK, UNIQUE and an index, observed from the pinned sqlite3 3.50.4 shell.
- [x] No statement answers `generated columns are not supported yet`.
- [x] Unit tests load a database file with a VIRTUAL and a STORED column and write it back; the pinned shell's `PRAGMA integrity_check` on such a file says `ok`, recorded in Notes.
- [x] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-418.

`touches` widened: `Evaluation`, `Functions` and `Session` hold the clock check of date functions, the size limit of `||` and the loading of
rows, which generated columns need; nobody else worked in Csvkit. ADR-0357 records the decisions.

Oracle: the sqlite3 3.50.4 Windows shell, `sqlite3.exe` SHA-256 `6f760756a86b6af84efdf61ddaa2bb2002e49f4a27b968283ae68813493d56ea`.
No SQLite source was read.

`PRAGMA integrity_check` says `ok` on a file with a VIRTUAL and a STORED column that Snip loaded, changed and saved, and on the same with
both kinds first, in the middle and last, short records, an INTEGER PRIMARY KEY, indexes on each kind, and UTF-16 text over 3,000 rows. The
shell's `.dump` and `SELECT rowid, *` of each file saved without a change were the same before and after.

Compared with the shell, statement by statement (rows or error) and then the saved file (`.dump`, every row, integrity_check):

- 178 chosen statements over 18 databases: 173 the same. The rest are functions Snip does not have (`changes()`, `last_insert_rowid()`,
  `total_changes()`, `OVER`) and the message for a parameter. Four hostile files are refused with SQLite's reason.
- 6,272 statements over 400 generated tables: 6,195 the same. 77 differ: SQLite gives an INTEGER for a whole number in a REAL generated
  column that passed through a temporary table, a loop error names another column when there is a partial index, and which of two
  missing columns is named. 780 of 784 saved files are the same; the 4 others hold such a REAL number copied by a statement.
  8 files are refused: SQLite had written a wrong type into a STRICT table's STORED column (ADR-0351).

BL-833 (Low) holds an older gap found here: an ordinary index's expression that fails for a new row is reported when the file is saved.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: b7dd77ff 42f65af4 f95f3883 5f9da278.
- 2026-12-24: Doing -> Done. Generated columns run as in SQLite 3.50.4, and files that hold them are read and written back.
