# Snip.Csvkit.Sql.UnitTests

Unit tests for `Snip.Csvkit.Sql.UnitLibrary`, in the same folder per stage (`Lexing/`, then `Parsing/` and so on).

Follow the root CLAUDE.md and `Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md`. Keep this project's own rules here, at most
8,192 characters.

- Expected tokens and values come from SQLite 3.50.4's documentation; each test class names its page and section,
  and a row whose answer the documentation does not give says "observed" (a sqlite3 shell, 3.53.2 for Lexing, 3.50.4 for Storage and Parsing; see the library's
  CLAUDE.md). Never pin a message from memory.
- Tests drive the public `SqlLexer`; each scanner's test class pins the token kinds that scanner produces.
- `Storage/StoredValues` writes a value as the shell shows `typeof(x) || ':' || x`, so rows read as the shell's output.
- `Functions/Registry/RegistryProbeFunction` registers itself from a module initializer; keep its name unique.
- Parsing tests compare whole trees with `Assert.AreEqual`, built with `Parsing/Expressions/ExpressionTrees.cs`;
  `SubquerySelectParser` stands in for the SELECT parser (first keyword, then one expression).
- `Functions/Numeric/FunctionCalls` and `Functions/Aggregates/AggregateCalls` call a built-in through the registry, so every
  row also shows the function registers itself; rows are SQL literals and answers read as `typeof(x) || ':' || x`.
- `Parsing/Select/SelectTrees` parses through the real `SqlSelectParser` (`ParseSelect`, `SelectErrorOf`, named apart from
  `ExpressionTrees`' `Parse` and `ErrorOf`). The `Parsing.Select` namespace hides `ExpressionTrees.Select` inside
  `Parsing.Expressions`, so tests there write `ExpressionTrees.Select(...)`.
