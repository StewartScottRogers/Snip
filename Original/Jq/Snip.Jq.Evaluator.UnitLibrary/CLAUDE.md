# Snip.Jq.Evaluator.UnitLibrary

Runs a jq syntax tree (Snip.Jq.Parser) over Snip.Jq.Json values as lazy generators, and holds the
catalogue builtins are registered in. Part of the jq port behind `snip json`.

- `Engine/`: `JqCompiler` (parse and resolve names, jq's compile errors), `JqCompilation` (run),
  `JqInterpreter` (one method per node, found through a table by node type), `JqError` (a jq error
  value), scope, patterns, arithmetic, ordering and indexing. ADR-0106 records the semantics.
- `Catalogue/`: `IJqBuiltin` (a C-function builtin: one call per combination of argument outputs,
  the last argument varying slowest) and `JqBuiltinCatalogue`, which the host fills.
- Path tracking and assignment go in `Paths/` (BL-239), C builtins in `Core/` (BL-240), builtin.jq
  in `Prelude/` (BL-241), each with tests in the same folder of the test project.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
