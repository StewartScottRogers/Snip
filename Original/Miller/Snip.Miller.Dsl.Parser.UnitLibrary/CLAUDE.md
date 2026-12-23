# Snip.Miller.Dsl.Parser.UnitLibrary

Parsing Miller DSL expressions for put and filter. Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules for this project

- `DslParser.Parse` is a recursive-descent translation of Miller 6.24.0's `pkg/parsing/mlr.bnf`
  (ADR-0085). The tree mirrors Miller's AST: node type, token type and token text are Miller's
  own names and text, so `DslSyntaxTreePrinter.Print` prints what `mlr put -v` prints.
- `Snip.Miller.Dsl.Parser.UnitTests/Fixtures/TreeCases.txt` and `ErrorCases.txt` hold output
  measured from the pinned `mlr`; add a case by measuring it (`mlr -n put -v '<program>'`),
  never by writing the expected tree by hand.
- Checks Miller makes after parsing (a `return` outside a func, a constant assigned to) are
  not parse errors and stay out of `DslParser`. `DslProgramValidator` (Go's `validate.go`) makes
  them and throws `DslValidationException`; the evaluator's `DslCompiler.Ingest` calls it for each
  DSL string. Its cases are `ValidationErrorCases.txt` and `ValidationPassCases.txt`, measured with
  `mlr -n put '<program>'`. Errors Go's CST builder raises later (a triple-`for` continuation, a
  slice assigned to, a function defined twice) belong to `DslCompiler`.
- Every node keeps the line and column where its token starts, as mlr's lexer counts them (lines
  from 1 at `\n`, columns from 1 in UTF-8 bytes; `DslSourcePosition`). A node whose token Miller
  makes up (`block`, `[]`, `{}`, `$[]`, `params`) sits at line 1 column 1, as mlr reports it; one
  that takes another node's token (`Parenthesized`, `CondBlock`) takes its position too.
- A walk that recurses once a level (of the program, the tree or a value) makes that call through
  `DslCallStack.Run`, with a static lambda, or a deep program ends the host's process (ADR-0254).
  `DeeplyNestedProgramTests` runs 5,000 levels of each construct on a 256 KB stack: a new
  construct that nests gets a row there and in the evaluator's test of the same name.
