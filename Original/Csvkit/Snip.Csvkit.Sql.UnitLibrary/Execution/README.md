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
  any column in the result set`. LIMIT and OFFSET apply to the whole.
- `SqlCommonTableBinder` serves a WITH clause's tables (`SqlCommonTables`) ahead of the statement's: each runs when first
  read, then is kept; one never read raises nothing; any may read the others; reading itself is `circular reference:
  name`; a column list of another width is `table name has N values for M columns`; names are made unique as a
  subquery's.

Known differences: SQLite flattens a UNION ALL subquery in FROM and compares each arm with its own affinity, and gives a
TEXT arm beside a numeric literal no affinity; here a compound column has one affinity, as SQLite's MATERIALIZED form
does. An aggregate of only outer columns inside a subquery does not make the outer query aggregate. The GROUP BY and
DISTINCT-argument checks run after FROM and WHERE have read the rows, so a runtime error there comes first.
