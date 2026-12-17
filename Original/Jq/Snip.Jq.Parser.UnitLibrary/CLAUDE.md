# Snip.Jq.Parser.UnitLibrary

Parsing jq programs into a syntax tree. Part of the jq port behind `snip json`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## How it follows jq-1.8.2's `src/parser.y` (ADR-0097)

- `JqParser.Parse` lexes with `Snip.Jq.Lexer` and runs `JqLalrDriver`, bison's LALR(1) skeleton, over `JqParserTables` (copied from jq-1.8.2's generated `src/parser.c`). Never edit the tables by hand: they are bison's output for jq's grammar.
- `JqGrammarActions` has one action per bison rule number (rule 2 onward, in `parser.y`'s order). An action builds a `Syntax` node or reports jq's `FAIL` message; it never stops the parse. Errors also come from the lexer's escape errors, reported when the token is read, as jq's `yylex` wrapper does.
- A program with any error has no tree (jq discards it). `JqParseResult.RenderErrors(newline)` writes each error as `locfile_locate` does; the caller adds `jq: N compile error(s)`.
- Tests pin trees by their S-expression (`ToString`) and errors by the bytes the pinned jq wrote, measured with `jq -n '<program>'`.
