# Snip.Csvkit.Sql.UnitLibrary

A hand-built subset of SQLite's SQL, the in-memory engine behind `snip csv csvsql --query` and `snip csv sql2csv`
(ADR-0153). Part of the csvkit port behind `snip csv`; serves csvkit only (ADR-0004). Today it holds the lexer,
`SqlLexer.Tokenize(sql)`; the value model, `Storage` (`SqlValue`, affinity, comparison, collation); the function registry;
the syntax tree (`Ast`) with the expression and SELECT parsers; and the numeric and aggregate functions.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Oracle: SQLite 3.50.4

csvkit's `sqlite://` runs on CPython 3.14's `sqlite3`, whose Windows and macOS installers ship **SQLite 3.50.4**
(CPython 3.14 changelog, 3.14.0rc2, gh-137134; unchanged through 3.14.11; read, never run). The oracle is SQLite
3.50.4's documentation (`sqlite.org/2025/sqlite-doc-3500400.zip`), pages cited by name:

- `lang_keywords.html`: the 147 keywords, and the four quoting forms ('string', "identifier", [identifier], `identifier`).
- `lang_expr.html`: section 2 (operators), section 3 (literal values: numeric literals with `_` separators, hexadecimal
  integers, strings with '' escapes, BLOB literals), section 4 (parameters `?`, `?NNN`, `:AAAA`, `@AAAA`, `$AAAA`).
- `lang_comment.html`: `--` through the next newline, `/* */` through the next `*/`, either to the end when unclosed;
  no nesting.

## Licence

SQLite and its documentation are public domain (sqlite.org/copyright.html). Only the documentation is read: **no SQLite
source is read**, so nothing here translates SQLite's code. No binary is pinned. Where the pages are silent (error text,
token extents) behaviour was observed from a sqlite3 shell (3.53.2 for the lexer, which agrees with the 3.50.4 pages;
3.50.4 for the rest) and each such test says "observed". Errors carry SQLite's text in a `SqlException`.

## Layout: one folder per stage

Each stage is its own folder and namespace (`Snip.Csvkit.Sql.<Stage>`), so lane tasks stay disjoint. Tests mirror the
folders in `Snip.Csvkit.Sql.UnitTests`. `SqlException` sits at the root, shared by every stage.

| Folder | Stage |
|---|---|
| `Lexing` | SQL text to tokens (present) |
| `Ast` | the syntax tree's node types (present) |
| `Parsing` | tokens to tree (`Expressions`, `Select`, `Statements`: see README.md) |
| `Storage` | values, type affinity, comparison and collation (present); in-memory tables, rows and indexes |
| `Evaluation` | see README.md |
| `Functions` | scalar, aggregate and date/time functions, one per file; `Registry` (present) finds them |
| `Execution` | running statements |
| `Session` | a connection: statements in order, transactions |

## Lexing

- `SqlLexer` skips white space (space, tab, line feed, form feed, carriage return: not vertical tab) and yields
  `SqlToken(Kind, Text, Value, Offset)`, comments included, then `EndOfInput` on every later call. It is pull-based
  because SQLite's parser asks for tokens one at a time: a syntax error before an unrecognized token is reported first.
- `SqlTokenScanner` picks a scanner by first character: `SqlWordScanner` (`SqlKeywords` decides keyword or identifier,
  ASCII case), `SqlQuotedScanner`, `SqlNumberScanner`, `SqlParameterScanner`, `SqlSymbolScanner` (the rest).
- An unrecognized token is a `SqlException` `unrecognized token: "<text>"`. Its text: an unclosed quote runs to the end
  of input; a number followed by name characters takes them (`1abc`, `0x`, `1e`); a misplaced `_` makes the whole
  number unrecognized (`1__0`, `1_`); a BLOB without an even count of hexadecimal digits runs to its closing quote.
- The lexer is purely lexical: whether an integer fits 64 bits, `?NNN` is in range, a hexadecimal literal is too big
  (`hex literal too big: 0x...`) or `#1` is allowed are the parser's and evaluator's questions.

## Storage (datatype3.html)

Gaps are observed from the 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, scratch folder, never committed).
- `SqlValue`: NULL, INTEGER (`long`), REAL (`double`; a NaN is NULL), TEXT, BLOB. `SqlTypeAffinity.OfDeclaredType` is
  section 3.1's five rules; `SqlAffinity.None` is an expression's "no affinity".
- `SqlAffinityConversion.Apply` stores a value as a column of an affinity would. Well-formed numeric text (`SqlNumericText`):
  sign, digits, fraction, exponent, white space around (VT included); no hex, no `_`. A whole REAL becomes INTEGER only
  strictly inside (-2^63, 2^63). REAL to TEXT (`SqlRealText`) is 15 significant digits: `1.0e+15`, `1.0e-05`, `Inf`.
- `SqlComparisonAffinity.ToApply` is section 4.2; `SqlValueComparer` is section 4.1's order (NULLs equal each other) with
  exact INTEGER-to-REAL comparison. Collations compare UTF-8 bytes: BINARY (memcmp, then length), NOCASE (ASCII fold,
  stops at a shared U+0000, then length), RTRIM (trailing U+0020 only). `SqlCollations.Find` throws
  `no such collation sequence: <name as written>`.

## Functions/Registry (ADR-0160)

One function per file; it adds itself to `SqlFunctionRegistry.BuiltIn` from a `[ModuleInitializer]` method. No list.
CA2255 flags a module initializer in a library, so each `Register` carries `[SuppressMessage("Usage", "CA2255")]`
citing ADR-0160. A method group used twice in one `Register` goes through one local delegate (an uncovered cache branch).

## Ast and Parsing/Expressions

- `Ast`: value-equal records (`SqlList<T>` for lists, written `[a, b]`) under the roots `SqlExpression` and
  `SqlStatement`. Every statement node `Parsing/Select` and `Parsing/Statements` need is already declared there.
  Alternative spellings share a node (`==` is `=`, `IS DISTINCT FROM` is `IS NOT`, `NOTNULL` is `IS NOT NULL`).
- `SqlTokenCursor` is shared by every parser: lazy, skips comments; its error is `near "<token>": syntax error`, or
  `incomplete input` at the end. `SqlExpressionParser` climbs `lang_expr.html` section 2; subqueries go through
  `ISqlSelectParser`. `SqlNameKeywords` lists the 89 keywords SQLite takes as names; they keep their written case.
- Observed from the 3.50.4 shell: ESCAPE takes the comparison level; an OR in a BETWEEN's lower bound is an error at
  the token after it; `FILTER` is a clause only before `(`; `CAST(x AS)` parses; the `?NNN` range error; RAISE's error.
  `OVER` is left at the cursor for the SELECT parser; DEFAULT is not a bare expression, so its parser reads it.

## Parsing/Select (lang_select, lang_with)

- `SqlSelectParser` is the `ISqlSelectParser`; `Parse(sql)` reads one whole SELECT. Observed: join word sets, implicit
  aliases, ORDER BY/LIMIT before a compound operator and after VALUES, VALUES row sizes, 500 terms, duplicate WITH names.
- **Refused** with `near "<keyword as written>": syntax error`: a window `OVER` (after `)`, before `(` or a name), a
  `WINDOW name AS` clause, `WITH RECURSIVE`, `INDEXED BY` (`NOT INDEXED` is dropped).
- A NATURAL join with ON/USING parses (SQLite refuses it after parsing). An alias on a parenthesized join wraps it as
  `(SELECT * FROM join)`, which SQLite resolves differently.

## Functions/Numeric and Functions/Aggregates (lang_corefunc, lang_mathfunc, lang_aggfunc)

Gaps in the pages are observed from the 3.50.4 shell. CPython 3.14's Windows and macOS builds both enable the math
functions (PCbuild defines `SQLITE_ENABLE_MATH_FUNCTIONS`; the macOS configure has no `--disable-math`).
- `SqlNumericArguments`: `abs`, `round`, `sum`/`total`/`avg` read TEXT and BLOB by numeric prefix (`SqlNumericPrefix`);
  math functions and `sign` take numbers and well-formed numeric TEXT only, else NULL. NaN is NULL; `ceil`/`floor`/
  `trunc` keep an INTEGER; `degrees` is `X * (180 / pi)`.
- `SqlDecimalRounding`: halves away from zero on the exact double, places held to 0..30, `trunc(X + 0.5)` with none.
- `SqlSummation`: compensated REAL sum with INTEGERs added exactly, plus a 64-bit sum (`integer overflow` only if all
  inputs were integers). `min`/`max` take a collation (`ICollatingAggregateFunction`); `SqlDistinctAccumulator` does
  DISTINCT. `sign` lives here, not in `Functions/Scalar`.