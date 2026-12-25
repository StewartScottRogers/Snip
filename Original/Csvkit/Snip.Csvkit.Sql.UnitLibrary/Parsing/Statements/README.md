# Parsing/Statements

`SqlStatementParser.Parse(sql, clauses)` turns SQL text into `SqlStatement` trees (`Ast/Statements`): SELECT,
CREATE TABLE, CREATE INDEX, CREATE VIEW, INSERT, REPLACE, UPDATE, DELETE, DROP TABLE/INDEX/VIEW/TRIGGER, BEGIN, COMMIT/END,
ROLLBACK, SAVEPOINT and RELEASE, separated by `;` (empty statements skipped). One parser class per statement or
clause, each citing its sqlite.org 3.50.4 page; rows a page leaves open were observed from the pinned sqlite3 3.50.4
shell, and their tests say "observed".

## The SELECT parser seam

SELECT, the `WITH` clause and UPDATE's `FROM` clause are read through `ISqlSelectClauseParser` (`ParseSelect`,
`ParseWith`, `ParseFrom`), which extends `ISqlSelectParser`. The SELECT parser (`Parsing/Select`) implements it; the
unit tests use `StatementClauseParser`, a small stand-in. A statement that starts with `WITH` has its clause read
first, then the SELECT, INSERT, REPLACE, UPDATE or DELETE after it.

## Decisions

- **CREATE TRIGGER.** `SqlCreateTriggerParser` sets `SqlTokenCursor.IsInTrigger` for the WHEN clause and body, where the other parsers then
  take RAISE and refuse a parameter, RETURNING, DEFAULT VALUES, an alias, a schema or INDEXED on what is written to (observed).
- **Outside the subset (ADR-0153).** CREATE VIRTUAL TABLE, a TEMP INDEX, PRAGMA, EXPLAIN,
  ALTER, VACUUM, ANALYZE, REINDEX, ATTACH and DETACH are SQLite's syntax error at the first keyword the subset does not
  take (`near "virtual": syntax error`), so they fail loudly rather than being skipped.
- **Errors left to execution.** Checks SQLite makes while it builds the schema are not the parser's: `duplicate column
  name`, `table "t" has more than one primary key`, `PRIMARY KEY missing on table t` (WITHOUT ROWID), `missing datatype`
  (STRICT), `AUTOINCREMENT is only allowed on an INTEGER PRIMARY KEY`, `default value of column [a] is not constant`,
  `subqueries prohibited in CHECK constraints`, `N columns assigned M values`.
- **Errors the parser gives (observed):** `unknown table option: <as written>`, `error in generated column "<column>"`,
  `syntax error after column name "<name>"` (COLLATE or ASC/DESC in a foreign key's or a view's columns),
  `parameters are not allowed in views`,
  `unsupported use of NULLS FIRST|LAST` (index, PRIMARY KEY, UNIQUE and upsert columns), and
  `RETURNING may not use "TABLE.*" wildcards`.
- **Parsed and not kept**, as the tree has no place for them and they change no result here: `NULL` and standalone
  `[NOT] DEFERRABLE` column constraints, foreign key actions and MATCH, a table CHECK's ON CONFLICT, AUTOINCREMENT
  inside a table PRIMARY KEY, `NOT INDEXED`, a transaction's name after `TRANSACTION`. `INDEXED BY` is refused at its
  keyword, as the SELECT parser refuses it.
- **DEFAULT** is not an ordinary expression: a literal, a sign and a literal, `(expr)`, or a bare name read as its
  string (`DEFAULT abc` is `'abc'`; unquoted TRUE/FALSE are 1/0). So `DEFAULT 0 NOT NULL` keeps NOT NULL.
- **Type names** are kept as written in `SqlColumnDefinition.TypeName`; the type takes every name, GENERATED and
  ALWAYS included. `SqlDeclaredType.Of` gives the type SQLite keeps (trailing `GENERATED ALWAYS` dropped, quotes
  removed SQLite's way), which affinity and `PRAGMA table_info` read.
- **Names** may be 'strings' wherever SQLite takes a table, column, index, constraint, savepoint or alias name.
  `CONSTRAINT name` names every later constraint up to the next comma, and may name none.
