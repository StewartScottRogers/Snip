# Snip.Csvkit.Sqlite.UnitLibrary

SQLite 3 database files for `snip csv sql2csv --db` and `snip csv csvsql --db` (ADR-0153 decision 2). Part of the csvkit
port; serves csvkit only (ADR-0004). It opens the database a SQLAlchemy URL names and saves what changed.

Follow the root CLAUDE.md. Keep this file under 8,192 characters.

## Oracle and licence

sqlite.org's `fileformat2.html` (public domain), cited by section. No SQLite source is read. Where the page is silent
the answer is observed from the sqlite3 3.50.4 shell on patched files, and the test says "observed".

## Reading/

`SqliteDatabaseReader.Read(stream, clock)` takes a seekable stream and returns a `SqliteDatabase`: the `Session`, with no
transaction open, `Kept` and `NotLoaded`. Every error is a `SqlException`; a failed read returns nothing.

| Type | Does |
|---|---|
| `SqliteDatabaseHeader` | the 100-byte header (1.3): page size, reserved bytes, page count, text encoding |
| `SqlitePages` | gives out each page once |
| `SqliteTableTree`, `SqliteTreePage`, `SqlitePayload` | a table b-tree's rows in rowid order (1.6), overflow chains (1.7) |
| `SqliteRecord`, `SqliteVarint` | the record format (2.1) |
| `SqliteSchemaEntry` | one `sqlite_schema` row (2.6) |
| `SqliteCreateStatement`, `SqlNesting` | check a schema row's text before the session runs it |
| `SqliteSessionLoader` | makes tables and indexes, fills them, makes views, restores `sqlite_sequence`, adds triggers |
| `SqliteTrigger` | a trigger's row, for the session to hold and refuse writes by (ADR-0311) |
| `SqliteKeptObjects`, `SqliteStatisticsTable` | statistics a save writes back beside the session (ADR-0299) |

- Index b-trees are not read: the session builds an index's keys from its table's rows.
- `NotLoaded` lists damaged triggers and `sqlite_stat` tables, and each view whose text the session cannot run or give back
  exactly (ADR-0182). No view's SELECT runs on loading. **A writer must not drop them silently**.
- Rows go in through `SqlSession.LoadStoredRows`, with their rowids and **no constraint checked**: SQLite checks them only on
  writing, so it reads rows that break NOT NULL, CHECK, UNIQUE or PRIMARY KEY. Later statements check as usual.
- Two rows of one UNIQUE key are both read, since the table's b-tree is what holds the rows and SQLite's scan returns both.
  An INSERT of the key fails until both are gone. SQLite's lookups through the index find one; ours find both.
- A record shorter than its table takes the missing columns' constant defaults (2.1), or NULL for any other DEFAULT
  (observed); values past the last column are ignored. A stored value still takes its column's affinity, unlike SQLite.
- A STRICT table's values must have their columns' types as stored: `non-INT value in t.a` (ADR-0351).
- A record has no value for a VIRTUAL generated column, and a STORED one's is read, not computed again (ADR-0357).

## The file is untrusted (ADR-0172)

- Each page belongs to one structure, so a page asked for twice is a cycle or is shared: malformed. The walk keeps its own
  stack. A page's cells may not add up to more than the page. A payload length is checked against the file's size before
  anything is allocated.
- The schema's text could be any SQL. It runs only when it parses as the plain CREATE TABLE or CREATE INDEX its row names.
  `SqlNesting` refuses very deep expressions first: the Sql library's parser recurses with no limit, and a stack
  overflow ends the process.
- Columns are at most 2,000 (SQLite's default limit), and values left to defaults at most 50,000,000 in all.
- `SqliteDatabaseReaderTests` changes every byte of a small file and cuts it at every length.
- No CHECK is evaluated on loading. Not bounded: what an expression of a unique index costs to evaluate for each row.

## Messages

| Message | When |
|---|---|
| `file is not a database` | no magic string, or a header field out of range (SQLite's text) |
| `database disk image is malformed` | a file cut short, or contradicting its format (SQLite's text) |
| `malformed database schema (t)`, `... - invalid rootpage` | a schema row of no known type, or a root page that is no integer (SQLite's text) |
| `unsupported file format` | schema format past 4 (SQLite's text) |
| `unsupported text encoding: N` | N is not 1 to 3; 0, a file with no tables yet, is read as UTF-8 |
| `database is in write-ahead log (WAL) mode, ...` | header version 2 in either field; SQLite opens these, Snip refuses |
| `could not decode text as utf-8` | text that is not in the file's encoding; never replaced |
| `cannot load table t: <reason>` | the session cannot hold the table, index or a row: the Sql library's reason |

Stricter than SQLite: a file missing any part of its last page, a cell pointer outside the cell area and rowids out of
order are malformed here. A whole file is refused for one table the Sql library cannot hold (WITHOUT ROWID, virtual) or one
row for which a UNIQUE index's term fails, which SQLite would read.
The reader sees only the stream: a hot `-journal` file beside the database (1.1) is for `SqliteDatabaseFile`, below.

## Writing/ (ADR-0174)

`SqliteDatabaseFile.Open(path, clock, files)` reads a file, or starts an empty database where there is none; `Session` is
used and committed; `Save()` replaces the file whole. This is the way to a database file: it knows what was read, so it can
tell what a save would lose. `ISqliteFileStore` is the file seam, `DiskSqliteFileStore` the real disk,
`ReadOnlySqliteFileStore` one that refuses every change (ADR-0183, the MCP server).

| Type | Does |
|---|---|
| `SqliteDatabaseFile` | the order of a save, and every refusal |
| `SqliteUnfinishedTransaction`, `SqliteFileContents` | a journal or `-wal` file beside the database; whether the file has changed |
| `SqliteDatabaseWriter` | one b-tree per `SqlCatalogue.MainObjects` entry, then `sqlite_schema` on page 1, then the header |
| `SqliteFileSettings` | the header fields a rewrite keeps |
| `SqliteTreeWriter`, `SqlitePageCells`, `SqlitePageWriter` | b-trees from the leaves up (1.6), overflow (1.7), page numbers past the lock-byte page (1.4) |
| `SqliteRecordEncoder`, `SqliteVarintEncoder` | the record format (2.1) |
| `SqliteIndexOrder` | index entries in the order of the file's text encoding |

- **The order of a save is what keeps the user's data**: check, create a uniquely named file beside the database, copy its
  permissions, write, flush to the disk, check again, rename. Only the new file is ever deleted.
- **Unfinished transactions (ADR-0296)**: opening and saving both ask `SqliteUnfinishedTransaction.RequireNone`, which looks
  beside the path as given and beside the file a link leads to, since SQLite uses the first on Windows and the second
  elsewhere. Opening asks again after reading, and compares the contents. No journal or log is ever changed or deleted.
- `UnixNamedPipe`: opening a pipe would wait for ever, so the disk store refuses one, and anything else it cannot seek in.
- An index entry is on a leaf or an interior page, never both. A table's interior keys repeat the largest rowid to their left.
- Page 1 has 100 bytes less, so the schema table's root may be an interior page with one child and no keys, as SQLite's is.
- After a change here, check files against the sqlite3 3.50.4 shell's `PRAGMA integrity_check`: the reader skips index b-trees.
- Not kept: auto-vacuum (BL-474). Refused: anything in `NotLoaded`.

## Connections/ (ADR-0179)

The way in for csvsql and sql2csv: `DatabaseConnection.Open(...)`, `Execute(sql)`, `UseThenClose(use, standardError)`. Read
`Connections/README.md` first. Errors are `PythonException` with SQLAlchemy's or csvkit's type and text. A URL's password
goes in no message. `Close` saves only when `SessionContents` finds the tables, indexes or rows different; anything new that
the writer takes from a session must be compared there too, or a change to it would be lost.

Translated from SQLAlchemy 2.1.10 (MIT, "Copyright 2005-2026 SQLAlchemy authors and contributors <see AUTHORS file>."); the
full notice is in `Connections/README.md`.
