# Snip.Jq.Evaluator.UnitLibrary

Runs a jq syntax tree (Snip.Jq.Parser) over Snip.Jq.Json values as lazy generators, and holds the
catalogue builtins are registered in. Part of the jq port behind `snip json`.

- `Engine/`: `JqCompiler` (parse and resolve names, jq's compile errors), `JqCompilation` (run),
  `JqInterpreter` (one method per node, found through a table by node type), `JqError` (a jq error
  value), scope, patterns, arithmetic, ordering and indexing. ADR-0116 records the semantics.
- `Catalogue/`: `IJqBuiltin` (a C-function builtin: one call per combination of argument outputs,
  the last argument varying slowest) and `JqBuiltinCatalogue`, which the host fills.
- `Paths/` (BL-239): `JqPathEvaluator` runs a filter in jq's path mode (each output a `JqTrackedValue`:
  value, path, value at the path, checked with `JqValueIdentity`, jq's `jv_identical`), and the
  assignment operators as builtin.jq's `_assign`/`_modify`. `JqPathEditing` (public) is jq's
  `jv_getpath`/`jv_setpath`/`jv_delpaths`, for the setpath/delpaths builtins to reuse. The engine
  reaches it through three hooks: the `JqAssignment` entry in `JqInterpreter.Evaluators` and the
  `path/1` and `getpath/1` intrinsics. Path mode follows calls into jq-defined functions only, so a
  builtin that must yield paths (select, recurse, first, limit, paths...) has to be a jq definition
  in `Prelude/`, not an `IJqBuiltin` (`path(last(.[]))` is an invalid path in jq-1.8.2 too).
- C builtins go in `Core/` (BL-240), builtin.jq in `Prelude/` (BL-241), each with tests in the same
  folder of the test project.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
