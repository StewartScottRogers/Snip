# ADR-0097: jq's parser runs jq-1.8.2's own bison tables

- Status: Superseded by ADR-0272 in its parser and tables; the actions, tree, rendering and constant checks stand
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-213)

## Context

`snip json` must report a syntax error with jq-1.8.2's exact bytes: bison's verbose message
(`syntax error, unexpected end of file, expecting '|' or ',' or ')'`), its location, and the
errors jq's grammar actions add after bison recovers (`Possibly unterminated 'if' statement`).
Measured with the pinned binary, the "expecting" list depends on bison's LALR states and default
reductions (`.a | (1` expects three tokens, `. as [$a] | $a]` only `end of file`), and jq goes on
parsing after an error, so a program can report several. A hand-written recursive descent parser
would get the tree right but could only guess at those lists and at recovery.

## Decision

- `Snip.Jq.Parser` runs bison's LALR(1) skeleton over the tables bison generated from
  `src/parser.y`, copied from the `src/parser.c` jq ships at tag jq-1.8.2 (`JqParserTables`):
  `yypact`, `yydefact`, `yypgoto`, `yydefgoto`, `yytable`, `yycheck`, `yyr1`, `yyr2`.
  `JqLalrDriver` translates the skeleton's shift, default reduction, verbose message (at most
  four expected tokens, none past that), error recovery (`error` token, three-token quiet
  period) and its 10,000-state limit (`memory exhausted`). jq's MIT licence covers `parser.c`,
  and bison's skeleton carries bison's exception for generated parsers (ADR-0003).
- `JqGrammarActions` holds one action per rule, indexed by bison's rule number, each building a
  syntax node or reporting what jq's action reports with `FAIL`. Lexer tokens map to bison
  symbol numbers in `JqTerminals`, with yytnamerr's display names.
- The tree is the syntax as written, not jq's bytecode blocks: `JqIndex`, `JqSlice`, `JqBind`,
  `JqFunctionScope` and so on, each with the byte span of the rule that built it; a call keeps
  the span of its name, as jq's `gen_location(@1, ...)` does. `ToString` renders an S-expression,
  the form the tests pin.
- Errors render as jq's `locfile_locate`: `jq: error: <message> at <top-level>, line L, column C:`,
  the line indented four spaces, and carets clipped to that line. The caller passes the line
  ending (CR LF for jq's Windows build), and writes the closing `jq: N compile errors` line.
- Constant checks (`Module metadata must be constant`, `Cannot use number (1) as object key`)
  cover literal numbers, `true`, `false`, `null`, strings without interpolation, arrays of
  constants and objects of constant entries. jq also folds constant arithmetic (`(1+1)`) and
  dumps a number key in decNumber's canonical form (`1E+3`); those need jq's value model, so
  they are filed as their own task.

## Consequences

Every syntax error message, location and recovery follows from jq's own tables, so a new case
needs a test, not a new rule. The tables are data: regenerating them for a newer jq means
copying its `parser.c` arrays again and checking the rule numbers in `JqGrammarActions`.
