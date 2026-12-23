# Evaluation

`SqlExpressionEvaluator.Evaluate(expression, scope)` turns an `Ast` expression into one `SqlValue` as SQLite 3.50.4 does
(`lang_expr.html`, `datatype3.html`); `IsTrue` reads a condition as WHERE does (section 14: cast to NUMERIC, zero false).
Behaviour the pages leave open was observed from the sqlite3 3.50.4 shell; tests say "observed".

## The seam

`ISqlEvaluationScope` is everything an expression asks of the statement running it, so evaluation does not depend on
execution: `TryResolveColumn` (value, affinity, collation), `BindParameter` (unbound is NULL), `RunSubquery` and
`ReadTable` (columns with affinity and collation, then every row), `ResolveAggregate` (an aggregate call's value for the
group) and `StatementTime` (`CURRENT_*` in UTC, and every `now` of the date and time functions). The SELECT executor
implements it; tests use a hand-written fake.

## Rules worth knowing

- Comparisons evaluate each side as an operand with its affinity and column collation: a column keeps both; CAST takes its
  type's affinity; unary `+` drops affinity but stays a column for collation; COLLATE keeps its operand's affinity; a
  scalar subquery carries its column's affinity but not its collation (observed). The explicit COLLATE is found by
  walking the operand's subexpressions, the outer of two nested ones first (observed).
- Arithmetic reads TEXT and BLOB by their numeric prefix (`'12abc'+1` is 13) without narrowing a whole REAL;
  `CAST AS NUMERIC` narrows a whole REAL in [-2^51, 2^51) to INTEGER (observed bounds). `%` casts to INTEGER and gives a
  REAL when either operand was one. Integer overflow gives a REAL; `/` or `%` by zero gives NULL.
- `-9223372036854775808` is an INTEGER; negating the hex literal `0x8000000000000000` is
  `hex literal too big: -0x8000000000000000` (observed).
- IN: a list's values have no affinity and use x's collation; a list of one value that refers to no column compares as
  `x = +y`, its COLLATE counting (observed). Row values compare item by item; sizes that differ are
  `row value misused` or `IN(...) element has N terms - expected M`.
- Names no column has: unquoted TRUE/FALSE are 1/0, an unqualified "double-quoted" name is a string (CPython's build
  allows it), else `no such column: t.x`.
- Function calls go through `SqlFunctionRegistry`; a function taking exactly the call's argument count wins over one
  taking any count, so `max(x)` is the aggregate. LIKE and GLOB are matched here (`SqlLikePattern`, `SqlGlobPattern`, also
  public for like()/glob() files); REGEXP and MATCH call regexp()/match() when registered.
- The syntax tree keeps no operator spelling, so messages that SQLite words with the operator as written (`GLOB()`,
  `REGEXP`) use upper case.
- `name(*)` of a scalar function is accepted for the date and time functions only (`IStatementTimeFunction`). Known
  difference: SQLite takes it for every function that takes no arguments, such as `char(*)` (observed; BL-576).
