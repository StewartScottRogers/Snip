# ADR-0085: Miller's DSL parser builds Miller's own AST shape, by recursive descent

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-173)

## Context

`Snip.Miller.Dsl.Parser` turns a `put` or `filter` program into a syntax tree for
`Snip.Miller.Dsl.Evaluator`. Miller 6.24.0 generates its parser from `pkg/parsing/mlr.bnf`
(an LR grammar with AST-building hints) and prints the tree it builds with `mlr put -v`. The
BCL has no parser generator, and no package may be added.

## Decision

- The parser is a hand-written recursive-descent translation of `mlr.bnf`, one method per
  precedence level or statement form, with the grammar's precedence and associativity
  (ternary right-associative, `**` right-associative with a signed right operand, unary
  operators looser than `??`, `???` and `**`, `.` tighter than `*`).
- The tree mirrors Miller's AST node for node: each `DslNode` carries Miller's node type, its
  token's type name and its token's source text, with children in Miller's order, so
  `DslSyntaxTreePrinter` prints what `mlr put -v` prints, and the evaluator can follow Miller's
  own tree walker. Types are Miller's names as strings, not a C# enum, because they are output.
- The lexer is lazy and takes the longest match, as Miller's generated lexer does, so a parse
  error before unreadable input is reported as the parse error, and unreadable input gives
  `mlr: lexer error: lexer: unrecognized input 'c'` with the character where the failed token
  starts. Error token text is quoted as Go's `%q`.
- The checks Miller runs after parsing (a `return` outside func or subr, a constant on the left
  of an assignment, and the rest of Miller's `validate.go`) are not parse errors and stay out of
  the parser: `DslProgramValidator`, beside it, makes them (BL-225). Those Miller makes while
  building the program (non-final triple-for continuations that are not assignments) belong to
  the evaluator's `DslCompiler`.

## Consequences

- Tree and error tests compare against fixtures measured from the pinned `mlr`; a grammar
  difference shows up as a printed-tree difference.
- The parser recognizes programs Miller's semantic checks reject (`return 1` at top level);
  the evaluator runs those checks on each DSL string before compiling it.
