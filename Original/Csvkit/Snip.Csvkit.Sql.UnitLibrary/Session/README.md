# Session

`SqlSession` is the connection csvsql and sql2csv use in place of SQLAlchemy's `connection.exec_driver_sql`. It composes
the parser, the executors and the function registry over one in-memory `SqlCatalogue`; its rules are those of CPython
3.14's `sqlite3` module, which SQLAlchemy calls (ADR-0171).

| Member | Does |
|---|---|
| `Execute(sql)` | runs one statement; returns a `SqlResult` (`ColumnNames`, `Rows`, `ReturnsRows`, `RowsAffected`) |
| `CreateTable(table, columns)` | CREATE TABLE from a list of `SqlColumnDefinition`; its CREATE text is laid out as AS SELECT's (ADR-0173) |
| `InsertRows(table, columns, rows, orConflict)` | one INSERT per row, as `executemany`; name `rowid` among the columns to give rowids |
| `HasTableOrView(table)` | whether `PRAGMA schema.table_info(name)` lists columns; a view that does not compile is its error, and no row is read |
| `LoadStoredRows(table, rows)` | internal, for `Snip.Csvkit.Sqlite`'s file reader alone: rows a database file holds, with no constraint checked (ADR-0172) |
| `Commit()`, `Rollback()` | end the open transaction, if any; `IsInTransaction` says whether one is open |
| `Catalogue` | the database, an `ITableSource`; `MainObjects` lists its tables, indexes, views and triggers with their CREATE text, rows and entries |

- One `Execute` is one statement: text after its `;` other than white space and comments is `You can only execute one
  statement at a time.`, and nothing runs. Blank text, comments and lone semicolons do nothing and return no rows.
- INSERT, UPDATE, DELETE, REPLACE and `InsertRows` open a transaction when none is open, so a later `BEGIN` is `cannot start a
  transaction within a transaction` and a `ROLLBACK` undoes them. Other statements, `WITH ... INSERT` included, open none.
- A parameter in `Execute`'s text is `Incorrect number of bindings supplied. ...`, as it has no value.
- Errors are the `SqlException` the failing stage threw, unchanged.
- Each run of a statement reads the injected `TimeProvider` once, in `NewStatementExecutor`, into the environment's
  `StatementTime`. `CURRENT_TIMESTAMP` and its kin show it, and it is every `now` of the date and time functions.

Known differences: SQLite finds unknown names while compiling, before CPython counts the bindings or opens a transaction;
here those come first, so `SELECT ? FROM missing` reports the binding, and `INSERT INTO missing ...` leaves an empty
transaction open.
