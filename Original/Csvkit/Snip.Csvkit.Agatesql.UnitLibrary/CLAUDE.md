# Snip.Csvkit.Agatesql.UnitLibrary

csvsql's `CREATE TABLE` text and its table loading (ADR-0153 decision 4): agate-sql 0.7.3's `make_sql_table` and
`to_sql_create_statement` (`agatesql/table.py`) over a hand port of SQLAlchemy 2.1.10's DDL compiler, type
compiler and identifier preparer, one dialect per file. csvsql with no `--db` and no `--query` prints what
`AgateSqlCreateStatement.Create` returns, plus a newline.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Layout

- `Tables/` - agate-sql: `AgateSqlTable.Make` (`make_sql_table`: type maps, `--min-col-len`,
  `--col-len-multiplier`, precision and scale, NOT NULL, the UNIQUE columns), `AgateSqlCreateStatement`
  (`to_sql_create_statement`, which does not pass `min_col_len` or `col_len_multiplier`), agate's
  `HasNulls`/`MaxLength`/`MaxPrecision` and the decimal length product.
- `Schema/` - the SQLAlchemy `Table`, `Column` and the column types agate-sql uses, one record each; a type
  dispatches to its `Visit*` on the type compiler.
- `Compiling/` - `SqlDdlCompiler` (`DDLCompiler.visit_create_table`), `SqlTypeCompiler`
  (`GenericTypeCompiler`), `SqlIdentifierPreparer` (`IdentifierPreparer`), the generic reserved words.
  Their members are virtual so a dialect overrides only what its SQLAlchemy dialect overrides.
- `Dialects/` - `SqlDialect` (a name, a preparer, a type compiler, a DDL compiler) and the partial static
  `SqlDialectRegistry`. **Each dialect is one folder, `Dialects/<Name>/`, holding a part
  `SqlDialectRegistry.<Name>.cs` whose property calls `Register(...)`, plus its own compiler subclasses and
  reserved words.** The parts share the registry's namespace `Snip.Csvkit.Agatesql.Dialects`; their helpers
  use the folder's (`Snip.Csvkit.Agatesql.Dialects.Sqlite`). Never list dialects in the registry's own file:
  its first lookup runs every part's initializer. `Default/` is SQLAlchemy's `StrCompileDialect`, used with
  no `--dialect` and not registered by name; `Mssql/`, `Mysql/`, `Oracle/`, `Postgresql/` and `Sqlite/` are the
  dialects of those names, which are all of csvsql's choices.
- `Naming/` - `CsvsqlTableNames`, csvsql's table name per input (`--tables`, `stdin`, the file's stem, with
  `posixpath` or `ntpath` rules).
- `Loading/` - `AgateSqlTableLoader.Load`, agate-sql's `Table.to_sql` on a `SqlSession` (Snip.Csvkit.Sql), always the
  `sqlite` dialect: drop, create and insert as `AgateSqlLoadOptions` says. `AgateSqlValueBinder` holds SQLAlchemy's bind
  processors, `AgateSqlRowBatches` the `--chunk-size` slices, `AgateSqlInsert` the INSERT with its `--prefix` texts. A view
  counts as a table for `checkfirst`, as `has_table` reads `PRAGMA table_info`. The caller commits,
  and turns `Insert` off for a table with no rows, as csvsql does. An error of SQLite's or of a value's conversion
  leaves as `SqlStatementException` (`AgateSqlDriver`), SQLAlchemy's class name and text with the statement and
  its parameters, whose `repr()`s `AgateSqlValueRepr` writes; `CompileError` and `ZeroDivisionError` stay bare.

## Rules

- Output is pinned from source (ADR-0066), and for `mssql`, `mysql`, `oracle` and `postgresql` also measured from
  the real csvsql in ADR-0195's container. Each test cites the agate-sql,
  SQLAlchemy or csvkit line it pins. Line numbers refer to agate-sql 0.7.3 `agatesql/table.py`, SQLAlchemy
  2.1.10 (tag `rel_2_1_10`) `lib/sqlalchemy/...` and csvkit 2.2.0.
- Errors are `PythonException` with SQLAlchemy's or agate-sql's type name and text (`CompileError`,
  `ConstraintColumnNotFoundError`, `NoSuchModuleError`, `ArgumentError`, `ValueError`); csvsql's handler
  prints `<Type>: <message>` and exits 1.
- Identifier lower-casing uses `ToLowerInvariant`, not CPython's full `str.lower`; they differ only for
  characters that make a name quoted either way.
- Translate only what csvsql's types reach; say in the doc comment which SQLAlchemy branch a method leaves
  out and why it is unreachable.

## Licences

agate-sql 0.7.3, csvkit and agate are MIT (`Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md`).
This library translates SQLAlchemy 2.1.10's source, confirmed MIT by BL-336
(`Documentation/Product/Upstreams/Csvkit.md`). Whatever ships it carries this notice, from `LICENSE` at tag
`rel_2_1_10`:

> Copyright 2005-2026 SQLAlchemy authors and contributors <see AUTHORS file>.
>
> Permission is hereby granted, free of charge, to any person obtaining a copy of
> this software and associated documentation files (the "Software"), to deal in
> the Software without restriction, including without limitation the rights to
> use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies
> of the Software, and to permit persons to whom the Software is furnished to do
> so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
> IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
> FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
> AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
> LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
> OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
> SOFTWARE.
