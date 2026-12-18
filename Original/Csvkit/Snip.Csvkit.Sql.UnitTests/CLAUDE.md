# Snip.Csvkit.Sql.UnitTests

Unit tests for `Snip.Csvkit.Sql.UnitLibrary`, in the same folder per stage (`Lexing/`, then `Parsing/` and so on).

Follow the root CLAUDE.md and `Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md`. Keep this project's own rules here, at most
8,192 characters.

- Expected tokens and values come from SQLite 3.50.4's documentation; each test class names its page and section,
  and a row whose answer the documentation does not give says "observed" (a sqlite3 3.53.2 shell; see the library's
  CLAUDE.md). Never pin a message from memory.
- Tests drive the public `SqlLexer`; each scanner's test class pins the token kinds that scanner produces.
