# Execution

Running statements over in-memory tables as SQLite 3.50.4 does. Each part is its own folder and namespace
(`Snip.Csvkit.Sql.Execution.<Part>`). Behaviour the pages leave open was observed from the pinned sqlite3 3.50.4 shell;
tests say "observed".

## Select (`lang_select.html`)

`new SqlSelectExecutor(environment).Execute(select)` runs a parsed SELECT and returns a `SqlSelectResult`: columns
(`SqlSelectedColumn`: name, affinity, column collation, explicit COLLATE) and rows.

### Seams

- `ITableSource.TryFindTable(name)` gives a table's columns (`SqlTableColumn`: declared name, affinity, collation) and
  rows in scan order. The session (BL-323) implements it over its catalogue; tests use a fake.
- `SqlSelectEnvironment` carries the tables, the function registry, the statement time, the bound parameters (by name as
  written, `?1`, `:p`; unbound is NULL) and three optional stages for the clauses this executor does not run. With none
  plugged in, each is refused with a `SqlException` that says so (`... are not supported yet`):
  - `ISqlGroupingStage.Group(core, orderBy, rows, emptyRow)` for an aggregate query: a core with GROUP BY or an aggregate
    call in its result columns. It returns one `SqlSelectFrame` per group kept by HAVING, made with `WithAggregates`;
    the executor then computes the result columns, DISTINCT, ORDER BY and LIMIT over those frames. The real one is
    `Grouping/SqlGroupingStage`; `Compound/SqlCompoundRunner` and `Compound/SqlCommonTableBinder` are the other two.
  - `ISqlCompoundRunner.Run(select, executor, outer)` for a compound body; `executor.ExecuteBody(part, outer)` runs a part.
  - `ISqlCommonTableBinder.Bind(with, executor, outer)` returns the tables a WITH statement reads; the executor runs the
    body over them.
- `SqlSelectFrame` is the `ISqlEvaluationScope`: FROM columns, then (in WHERE, ON and ORDER BY) the result aliases, then
  the outer statement's row. `RunSubquery` and `ReadTable` run through the executor with the frame as the outer row, so
  scalar, EXISTS and IN subqueries work correlated or not. An aggregate outside a group is
  `misuse of aggregate function name()`.

### Order of work (`SqlCorePlan`, `SqlCoreRun`)

1. FROM (`SqlFromCompiler`): tables, subqueries (run once, their column names made unique), joins. Errors:
   `no such table: name` (also any table-valued function: none is built in), `a NATURAL join may not have an ON or USING
   clause` (after the right side is found), `cannot join using column c - column not present in both tables`.
2. Names, before any row is read, so an empty table still errors, in SQLite's order: LIMIT, OFFSET, result columns,
   WHERE, each ON left to right, HAVING, ORDER BY, then (in the grouping stage) GROUP BY (`SqlReferenceCheck`: no such
   column, ambiguous column name, no such function, wrong number of arguments, misuse of aggregate in WHERE/ON/LIMIT/
   OFFSET or inside another aggregate's arguments, ORDER BY or FILTER, whose names it checks too). Then DISTINCT's and
   ORDER BY's collations. Observed: right after the result columns, a HAVING in a core that is no aggregate query is
   `HAVING clause on a non-aggregate query`; after ORDER BY, an aggregate there is `misuse of aggregate: name()`, naming
   the last one.
3. LIMIT and OFFSET values: integer after NUMERIC affinity, else `datatype mismatch`; negative LIMIT is none, negative
   OFFSET is 0.
4. Rows: a nested loop in FROM order (`SqlJoinNode`); WHERE; grouping; result rows; DISTINCT (first of equals); a
   stable ORDER BY; OFFSET and LIMIT.

Row order without ORDER BY is unspecified in SQLite. The executor gives the shell's order for these plans (scan order,
left table outermost, a RIGHT/FULL join's unmatched right rows last), which is what csvsql prints; tests pin it as
observed.

### Rules worth knowing

- Joins: USING and NATURAL merge each pair into one visible column read as coalesce(left, right) with the left's name,
  affinity and collation; the left column is the leftmost visible one of that name. `*` shows it once; `t.*`/`u.*` show
  each side's own. Comparison is `left = right` with each side's affinity.
- Qualified names: `x.c` reaches every source named `x` (alias, else table name; ASCII case ignored);
  `schema.x.c` only a table (by alias or name) in that schema. Two matches are `ambiguous column name: x.c` as written.
- `rowid`, `oid` and `_rowid_` (`SqlRelation.Find`) read a table's or `sqlite_schema`'s rowid only when no source the reference may
  name has a column so named; two tables' rowids are `ambiguous column name: rowid`. The result column is named by the
  INTEGER PRIMARY KEY, else `rowid`, however it is written. `*`, USING and NATURAL never see it; a subquery, view or common
  table expression has none, so there the name goes on to the outer statement. An INTEGER PRIMARY KEY is read in its place;
  else the scan puts the rowid after the table's last value, only when `SqlRowIdNames.AreWrittenIn` finds one of the names in
  the core, so any other SELECT carries nothing more.
- `*` expands with SQLite's qualification check: two sources of one kind sharing a name and a column are
  `ambiguous column name: main.x.b` (`*.x.a` for subqueries); a table and a subquery are of different kinds.
- Result names: alias; else a bare column's declared name; else the expression as written. Inside a FROM subquery: alias;
  else a column reference's name as written past COLLATE (`t.A` is `A`); an unquoted TRUE/FALSE is `columnN`; else as
  written; then duplicates (ASCII case ignored) lose a `:digits` ending and take `:1`, `:2`...
- ORDER BY: past COLLATE, an integer literal up to 2^31-1 with unary +/- is an ordinal (`Nth ORDER BY term out of range -
  should be between 1 and N`); a larger one, a REAL or a string is a constant. A bare alias wins over a FROM column; in an
  expression FROM columns win. Collation: the term's COLLATE, the named column's, the column the expression is, BINARY.
- A FROM subquery's column keeps the expression's affinity and collation (explicit COLLATE first, then the column's);
  an unknown COLLATE there, in DISTINCT or in ORDER BY is `no such collation sequence: name`, but not in a plain result.

### Known differences from SQLite

- Triggers: a wrong name in one is found when it runs, SQLite's as the statement compiles, even with no row or WHEN 0. RETURNING is
  computed before all AFTER triggers but those of DO UPDATE, SQLite's after those of `temp` on a table of `main`, which run in the order of a
  hash table there and of their making here. `sqlite_sequence` is written with each row, not as the statement ends, which only a
  trigger that reads it sees. In an UPDATE of a view its alias qualifies a column; SQLite takes only the bare name. A RAISE in a
  SELECT whose rows LIMIT, DISTINCT or ORDER BY then drops may still be raised.
- `(t JOIN u) AS x`: the parser stores it as `(SELECT * FROM t JOIN u) AS x`, so it behaves as that subquery: `x.b`
  resolves (as in SQLite), but `t.b` is `no such column` (SQLite resolves it), `x.*` works (SQLite: `no such table: x`)
  and `*` is `a, b, c` for USING (SQLite: `b, a, c`) or `a, b, b:1, c` for ON (SQLite: `ambiguous column name: b`).
- An unaliased parenthesized join on the right, `t JOIN (u JOIN v)`, keeps its columns' names; SQLite renames repeats
  (`b:1`) as for a subquery.
- Past `:4`, SQLite gives a repeated subquery column name a random number (observed); here the count goes on.
- SQLite folds `x AND 0` before checking names, so `WHERE nocol AND 0` is no error there; here it is `no such column`.
- A subquery's names are checked when it first runs, so one inside an expression over no rows raises nothing.
- An alias reached from WHERE, ON or ORDER BY carries its expression's affinity, and BINARY as its column collation.

## Grouping (`lang_select.html` sections 2.4 and 2.5, `lang_aggfunc.html`)

`SqlGroupingStage` checks GROUP BY (`SqlGroupByPlan`), then that each DISTINCT aggregate call has one argument
(`DISTINCT aggregates must have exactly one argument`), groups the rows, and keeps the groups HAVING holds for. Observed
from the pinned shell, tests say so:

- GROUP BY terms read as ORDER BY's: an ordinal (`Nth GROUP BY term out of range - should be between 1 and N`), an alias
  only when no FROM column has the name, else an expression; none may be or name an aggregate (`aggregate functions are
  not allowed in the GROUP BY clause`). Values group under the term's COLLATE, else the result column's or column's
  collation; NULLs together, `1` with `1.0`, not with `'1'`. Groups come out in their values' order (SQLite promises
  none; csvsql prints the shell's), rows in scan order. Without GROUP BY: one group, a row of NULLs over no rows.
- Each aggregate call (`SqlAggregateRun`) is computed when first asked for, then kept for the group: FILTER, then its
  ORDER BY (stable), then DISTINCT under the argument's collation; `min`/`max` compare under it too.
- Bare columns read the group's first row, or, when the query has a one-argument `min()`/`max()`, the row the last one
  written (result columns, HAVING, ORDER BY) took: the last row stepped while it was NULL or that changed it.
- A single-row VALUES runs as the SELECT of its values (`VALUES (count(*))` is 1); in several rows an aggregate is
  `misuse of aggregate: name()` once every name is checked.

## Compound (`lang_select.html` sections 3 to 5, `lang_with.html`)

- `SqlCompoundRunner` runs each SELECT through `ExecuteBody`, grouped from the left, then compares widths
  (`SELECTs to the left and right of UNION ALL do not have the same number of result columns`). UNION, INTERSECT and
  EXCEPT keep one of each set of duplicates and return rows in their values' order; which duplicate (`1` or `1.0`)
  follows the shell: without ORDER BY the last (UNION: of left then right; INTERSECT/EXCEPT: of the left), with ORDER BY
  the first of the right, else of the left. Rows compare under the left column's collation (COLLATE or column), else the
  right's; the result keeps the left SELECT's names and collations, and the affinity both sides share (one side's when
  the other has none, the left's when both are numeric, else none).
- ORDER BY on a compound: ordinal, else the first SELECT from the left with a result column whose alias or expression the
  term is (a column by name; a qualified term only where its table is a source), else `Nth ORDER BY term does not match
  any column in the result set`. A rowid's name matches any name of the same rowid. LIMIT and OFFSET apply to the whole.
- `SqlCommonTableBinder` serves a WITH clause's tables (`SqlCommonTables`) ahead of the statement's: each runs when first
  read, then is kept; one never read raises nothing; any may read the others; reading itself is `circular reference:
  name`; a column list of another width is `table name has N values for M columns`; names are made unique as a
  subquery's.

Known differences: SQLite flattens a UNION ALL subquery in FROM and compares each arm with its own affinity, and gives a
TEXT arm beside a numeric literal no affinity; here a compound column has one affinity, as SQLite's MATERIALIZED form
does. An aggregate of only outer columns inside a subquery does not make the outer query aggregate. The GROUP BY and
DISTINCT-argument checks run after FROM and WHERE have read the rows, so a runtime error there comes first.

## Statements (`lang_createtable.html`, `lang_insert.html`, `lang_update.html`, `lang_delete.html`, `lang_conflict.html`, `lang_upsert.html`, `lang_returning.html`, `lang_transaction.html`, `stricttables.html`, `gencol.html`, `withoutrowid.html`)

`new SqlStatementExecutor(catalogue, environment).Execute(statement)` runs CREATE TABLE, CREATE INDEX, CREATE VIEW, DROP, INSERT,
REPLACE, UPDATE, DELETE, BEGIN, COMMIT/END, ROLLBACK [TO], SAVEPOINT and RELEASE over a `SqlCatalogue` and returns a
`SqlStatementResult`: the rows written (`changes()`), 0 for the rest, and a RETURNING clause's columns and rows. SELECT runs through its `Select` executor, whose tables are
the catalogue's and its views (`SqlTablesAndViews`).

### Seams

- `SqlCatalogue` is the database and the `ITableSource` of its tables, not its views: tables, indexes and views of `main` and `temp` (an unqualified name
  finds `temp` first), the open transaction (`IsInTransaction`), and the `SqlJournal` of undo actions every change goes
  through. A statement that fails undoes to where it began (not under FAIL); ROLLBACK [TO] undoes to the start or the
  savepoint; outside a transaction the journal is forgotten as each statement ends. `sqlite_sequence` is a real table,
  made with a schema's first AUTOINCREMENT table.
- `SqlTableRowScope` is the `ISqlEvaluationScope` of one row of the target table (WHERE, SET, CHECK, index terms):
  a column bare, after the alias (else the table's name) or its schema, then `rowid`/`oid`/`_rowid_`. Subqueries run
  through the SELECT executor with the row as outer row. With no row, names resolve to NULL, so `SqlReferenceCheck`
  checks them before any row is read.

- `SqlCatalogue.MainObjects` and `TempObjects` list a schema's tables, indexes, views and triggers in creation order (ADR-0173): `Type`,
  `Name`, `TableName` and `Sql` as `sqlite_schema` shows them; a `SqlSchemaTable` also its columns, INTEGER PRIMARY KEY
  position, rows by rowid (or a WITHOUT ROWID table's by its key) and that key's `KeyTerms`; a `SqlSchemaIndex` its entries in b-tree
  order and the collation and direction of each of an entry's values. `sqlite_schema`, `sqlite_master` and their `temp` twins read the
  same list (`SqlSchemaTables`).

### Rules worth knowing (observed)

- Rows are stored with each column's affinity; an INTEGER PRIMARY KEY (declared type exactly INTEGER; a column's
  `PRIMARY KEY DESC` is not one, a table's is) holds the rowid. A rowid given goes through INTEGER affinity and must be an
  integer, else `datatype mismatch`; none is one more than the largest; AUTOINCREMENT (`autoinc.html`) never reuses one.
- Constraints are checked in SQLite's order: NOT NULL by column, CHECK, the rowid, then UNIQUE constraints and indexes
  newest first with ON CONFLICT REPLACE ones last. The statement's OR wins over the constraint's. REPLACE gives NOT NULL
  its DEFAULT (else ABORT), is ABORT for CHECK, and deletes the rows in the way. Unique keys are hashed so a conflict is
  found without a scan; NULL never conflicts. Messages: `NOT NULL constraint failed: t.c`, `UNIQUE constraint failed: t.a,
  t.b` (or `index 'name'` with an expression), `CHECK constraint failed: <name, else the condition as written>`.
- An UPDATE, a DO UPDATE too, is held only to the constraints of what it sets, whether or not the value differs (ADR-0172): a key or
  CHECK that depends on a column or rowid set (`SqlColumnsRead`), NOT NULL of a column set, and NOT NULL of every generated column.
  A row of a database file that breaks another constraint already keeps its values and is refused nothing.
- STRICT tables (ADR-0351): `SqlStrictType` is the six datatypes; a column of another is `missing datatype for t.a` or `unknown
  datatype for t.a: "VARCHAR"`, found after the UNIQUE and PRIMARY KEY columns are looked up and before the CHECKs. The PRIMARY
  KEY's columns are NOT NULL, but a NULL INTEGER PRIMARY KEY takes the next rowid. An ANY column converts nothing. Affinity is applied,
  then `cannot store TEXT value in INT column t.a`: after NOT NULL and before the first CHECK, or without a CHECK after the rowid
  and before the first UNIQUE index. So `ON CONFLICT(id) DO NOTHING` can skip a row of the wrong type. Every OR is ABORT for it.
- Generated columns (ADR-0357): `SqlGeneratedColumnRules` checks them at CREATE, `SqlGeneratedColumns` computes them, each after those
  it reads, with the column's affinity. Writing a row computes all, before its constraints are checked, so an error keeps the row out
  under any OR. A row loaded from a file has a null reference in a VIRTUAL column's place until `SqlTable.ValueIn` or a SELECT's
  `SqlBoundColumn` reads it: never index a table's row directly. NOT NULL looks at the ordinary columns first, and REPLACE is ABORT
  for a generated one. An INSERT without a column list gives values for the ordinary ones. A date function that reaches the clock or
  the time zone fails when the row is computed (`ISqlEvaluationScope.DeterministicPlace`). VIRTUAL columns in a circle fail at
  CREATE; a circle through a STORED one fails every INSERT and UPDATE.
  A STRICT table with one holds its ordinary columns to their types before computing, so before NOT NULL and any conflict.
- WITHOUT ROWID tables (ADR-0364): `SqlTable.PrimaryKey` is set, a `SqlPrimaryKey` over one of the table's constraint indexes, which the
  schema does not list. The rows are numbered as they come, and the numbers stand where a rowid table has rowids; nothing shows them, so
  `rowid`, `oid` and `_rowid_` are no columns. Scans are in the key's order, with its collations and directions. The key's columns are NOT
  NULL, whatever the key's own ON CONFLICT; INTEGER PRIMARY KEY takes any type and is not filled in. The key is checked in turn as any
  UNIQUE constraint, by its place among them, but INTEGER PRIMARY KEY counts as the newest. `PRIMARY KEY missing on table t` and
  `AUTOINCREMENT not allowed on WITHOUT ROWID tables` come after a STRICT table's datatypes and before the CHECKs.
- INSERT reads its whole source first. UPDATE computes every changed row from the old rows, then writes them in scan
  order, each checked against the table as it is by then. It finds a row again by its rowid or PRIMARY KEY: a row a REPLACE removed is
  skipped, unless the REPLACE put another there, which is then changed (`UPDATE OR REPLACE t SET a = a + 1` over the key). DELETE finds every row first.
- Upsert: `SqlUpsertTarget` finds the constraint a target names (terms in any order; no COLLATE matches any collation; a partial
  index needs its own WHERE; `SqlSameExpression`), of several the one checked first. `SqlUpsertPlan` checks the constraints that have a clause first, in the
  clauses' order, then the rest as ever, which a clause without a target acts on. A clause that can never act is not
  checked past its target. `SqlUpsertAction` updates the row in the way under ABORT; `excluded` has the new row's defaults, affinities and
  rowid. NOT NULL and CHECK fail before any clause acts. A skipped or updated row still uses up its AUTOINCREMENT rowid.
- RETURNING (`SqlChangedRows`): each row computed right after it is written, so a subquery sees the rows changed so far. It
  reads the changed table only, by its own name: no alias, schema, `excluded` or FROM table. No aggregates.
- UPDATE finds its rows first, then computes and writes them one by one. A subquery in SET or DO UPDATE runs once when nothing in it names a
  column outside it (`SqlKeptSubqueries`; `SqlCorrelationCheck` plans it to find out), else for each row, seeing the rows written so far.
- UPDATE, DELETE and a SELECT from one table find rows by key (`SqlKeyLookup`, ADR-0437) where WHERE sets the rowid or every column of a
  unique index equal to a value; WHERE is still evaluated for the rows found. Whatever could give other rows, order or errors is a scan.
- UPDATE FROM (`SqlUpdateFromRun`): the table joined to the FROM clause, whose ON conditions and subqueries do not see the table.
  Each row changes once, from the last joined row WHERE is true for. Naming the target itself in FROM without another
  alias is `target object/alias may not appear in FROM clause: t`.
- WITH on a DML statement goes through the common table binder, as SELECT's.
- CREATE text (`schematab.html`): `CREATE TABLE ` or `CREATE [UNIQUE] INDEX `, then the text from the unqualified name on: a
  table's through its `)` (with table options, up to the token after them), an index's up to the `;` or the end. AS SELECT
  composes its text (`SqlCreateTableText`). UNIQUE and PRIMARY KEY constraints on the same columns and collations share
  one `sqlite_autoindex_t_N`, whose `sql` is NULL.
- Schema errors raised at CREATE: duplicate column, two primary keys, AUTOINCREMENT off an INTEGER PRIMARY KEY,
  non-constant DEFAULT (columns, subqueries, parameters; `random()` is allowed), CHECK with a subquery, parameter or
  unknown name, expressions in PRIMARY KEY/UNIQUE, reserved `sqlite_` names, `unknown database`, TEMP rules.
  A DEFAULT calling a non-scalar function fails when used: `unknown function: name()`.
- Views (`lang_createview.html`, ADR-0182): `SqlViewExpansion` checks a view and all it reads before it runs (circular, too
  deep, too many references); `SqlTablesAndViews` runs it when first read and keeps its rows until something it read changes (`SqlTableReads`).
  A view in `main` sees only `main` (`no such table: main.t`) and may name no other schema; one in `temp` sees both. The
  reading statement's WITH tables and rows are not visible in it. Writing to one is `cannot modify v because it is a view`,
  once its own SELECT is found to compile (`SqlTablesAndViews.RequireCompiles`, ADR-0303: `ChecksNamesOnly` runs it
  over one row of NULLs). Its columns are named as a FROM subquery's, but a bare column by its declared name.
- Triggers (`lang_createtrigger.html`, ADR-0429): `SqlWriteTarget` finds the table or view a statement writes to and the triggers its writes
  fire (`SqlRowTriggers`); `SqlTriggerProgram` runs one for a row. The latest made runs first, those of `temp` on a table of `main` before
  all of its own, and none while it is running (`recursive_triggers` is off); more than 100 within one another are `too many levels of
  trigger recursion`. A trigger of `main` sees only `main`. NEW and OLD are `SqlTableRowScope`s, `SqlStatementContext.TriggerRow`.
  - BEFORE sees NEW with the affinities applied and rowid -1 when none is given. STRICT types and a rowid that is no integer are checked
    before it, all else after it. A row it moves or deletes is not written or counted, and the columns an UPDATE does not set are read again.
  - RAISE(IGNORE) ends the row's triggers and, before the write, the row; ABORT, FAIL and ROLLBACK end the statement as a conflict does.
  - The outer statement's `OR` overrides those in its triggers, all the way down; DO UPDATE's triggers run under ABORT, and a DELETE hands
    none on. ON CONFLICT clauses stand.
  - INSTEAD OF makes a view writable for its event (`SqlTable.IsViewRows`): the write counts no row, and UPDATE FROM fires once for each joined row.
  - A trigger whose text does not parse, or uses SQL that is not here, is never run or passed over: a statement with a row to write
    fails before the first (`SqlRowTriggers.RequireRunnableFor`), whatever the trigger's event.
- Foreign keys are parsed and not enforced: CPython leaves `PRAGMA foreign_keys` off.

### Known differences from SQLite

- In SET, a subquery that names the row reads all its tables, FROM subqueries, views and common tables as they are by then. SQLite reads some
  as they were for the first row: the automatic index of a join, a subquery that groups in a join, and a common table that groups and is named twice.
- Names in a subquery that no row evaluates are not checked, and a subquery's GROUP BY, ORDER BY, LIMIT and OFFSET may name a column of the
  statement around it: `no such column` in SQLite.
- An UPDATE or DELETE of a WITHOUT ROWID table goes in the key's order; SQLite may go in that of another index, which shows in the order of
  RETURNING and in which rows OR IGNORE, OR REPLACE and OR FAIL change. In a UTF-16 file text is ordered as in UTF-8.
- A whole number in a generated column of type REAL is always REAL here; SQLite sometimes gives an INTEGER where the column passes
  through a sorter, a temporary table or an automatic index (some ORDER BY, joins, RETURNING and INSERT ... SELECT).
- Of a circle through a STORED column, SQLite may name another column in the error when the table has a partial index.
- A STRICT table holds a STORED column to its type; SQLite only when the table has a CHECK (ADR-0357).
- A generated column that calls `changes()`, `total_changes()` or `last_insert_rowid()` is `no such function`, as those are not
  here, and a parameter in one is the session's count of bindings. Both are refused in SQLite's own words there.
- In an open transaction the shell keeps the rows written before a STRICT table's type error when nothing else in the statement
  could abort it (OR FAIL, IGNORE or ROLLBACK, or a table with no constraint). Here the statement is always undone (ADR-0351).
- An UPDATE checks a STRICT table's types before the rowid when the table has any CHECK, SQLite when one reads a column that is set.
- In a DO UPDATE for a rowid that is taken, SQLite's `excluded` has the values before their affinity unless the table has a CHECK
  (`typeof(excluded.v)` is `text` for `'5'` in an INT column); here affinity is always applied.
- A string as a PRIMARY KEY or UNIQUE column (`PRIMARY KEY('a')`) is refused; SQLite takes it as the name.
- UPDATE FROM: SQLite leaves open which of several joined rows it takes; where it makes an automatic index the shell takes
  the last in that index's order, not in scan order. An aggregate in SET is `misuse of aggregate
  function count()`; SQLite groups all the joined rows into one and updates its row.
- An upsert target or WHERE matches an index's expression however names are cased, quoted or qualified only through operators,
  function arguments, CAST and COLLATE; inside any other node (`IN`, `CASE`, `BETWEEN`) they must be written alike.
- An INSERT OR FAIL that fails leaves `sqlite_sequence` counting the rows it kept; SQLite writes the count only when a
  statement ends well.
- `AUTOINCREMENT` inside a table's `PRIMARY KEY (...)` is not kept by the tree, so it neither raises its error nor
  chooses rowids as AUTOINCREMENT.
- Past the largest rowid without AUTOINCREMENT, SQLite picks an unused rowid at random; here the lowest unused positive.
- `SET (a) = (SELECT 1, 2)` is `sub-select returns 2 columns - expected 1` (SQLite: `1 columns assigned 2 values`): the
  tree keeps no parentheses around one column.
- Compiling a view evaluates its expressions over NULLs, so an error a constant raises (`abs(-9223372036854775807-1)`, `LIMIT 'x'`)
  is reported where SQLite would compile it, and an unknown name in a subquery of an unused CASE branch, or behind HAVING, is not.
- A view read twice by one statement gives the same rows, even with `random()`. `v(1)` over a view is `no such table: v`
  (SQLite: `'v' is not a function`).
- `sqlite_schema`'s `rootpage` counts the tables and indexes from 2, as nothing here has pages: SQLite's number until a table outgrows
  a page or an object is dropped. A column cannot be qualified by the schema table's other name
  (`sqlite_master.name FROM sqlite_schema`), which SQLite allows.
- A `CREATE` tree built without its text (`Definition`) is refused for an index, for table constraints and for a DEFAULT
  that is not a literal.
- Non-deterministic functions in an index are found by name (`random`, `randomblob`, `changes`, `last_insert_rowid`,
  `total_changes`; `deterministic.html` 2), not date functions given `'now'`.
