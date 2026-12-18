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
- `Core/` (BL-240, ADR-0131): jq's C builtins, one `IJqBuiltin` per file, added by
  `JqCoreBuiltins.Register(catalogue, host)`. `IJqProcessHost` gives `env`, `input_filename`,
  `input_line_number` and the `debug`/`stderr` sinks; `JqMessageText` renders their stderr bytes;
  `halt`/`halt_error` throw `JqHalt` (not a `JqError`, so `try` misses it). `JqSorting` is jv_sort,
  jv_group, jv_unique and minmax_by as stable merge sorts. `range/2` (`Core/JqRange`) and `debug/1`
  are engine intrinsics, since they are generators. NaN orders as jq's does (`JqValueOrder`).
- `Prelude/` (BL-241, ADR-0139): `JqPrelude` is jq-1.8.2's builtin.jq in jq, less the families the
  Builtins libraries own (strings and regex, paths, dates, `abs`). `JqCompiler` binds, before the
  program, each definition whose calls resolve against the intrinsics and the catalogue; one whose
  C builtin is missing is left out (so `sort_by/1 is not defined`). A builtin.jq definition another
  task ports goes in `JqPrelude.Source`, in builtin.jq's order. `last/1` (bytecoded in builtin.c)
  is an engine intrinsic; `_strindices` is in `Core/`.
- Known limit (measured by BL-242, BL-300 removes it): each step of a recursive jq generator
  (`repeat`, `while`, `until`, `range/3`, `recurse`, a self-call in tail position) nests C#
  generators, so a few thousand steps overflow a default .NET stack where jq-1.8.2 runs a million.
- Tests sit in the same folder of the test project.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
