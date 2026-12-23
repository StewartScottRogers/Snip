# Snip.Jq.Parser.UnitLibrary

Parsing jq programs into a syntax tree. Part of the jq port behind `snip json`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## How it follows jq-1.8.2's `src/parser.y` (ADR-0272, and ADR-0097 for the actions and errors)

- `JqParser.Parse` lexes with `Snip.Jq.Lexer` and runs `JqProgramParse`, Snip's own shift-reduce loop with its stack on the heap, over `JqParserTables`. Never open Bison's skeleton, jq's generated `src/parser.c` or the deleted `JqLalrDriver.cs` in git's history to change them: that code must stay out of Snip.
- `JqParserTables` is derived, never edited by hand. The grammar is `JqGrammar` in the unit tests; after changing it, run `JqParserTablesTests` and paste the arrays the failing test prints.
- `JqGrammarActions` has one action per grammar rule, numbered from 0 in `parser.y`'s order. An action builds a `Syntax` node or reports jq's `FAIL` message; it never stops the parse. Errors also come from the lexer's escape errors, reported when the token is read, as jq's `yylex` wrapper does.
- A program with any error has no tree (jq discards it). `JqParseResult.RenderErrors(newline)` writes each error as `locfile_locate` does; the caller adds `jq: N compile error(s)`.
- Tests pin trees by their S-expression (`ToString`) and errors by the bytes the pinned jq wrote, measured with `jq -n '<program>'`.
