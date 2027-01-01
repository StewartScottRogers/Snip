# Snip.Jq.Evaluator.UnitLibrary

Runs a jq syntax tree (Snip.Jq.Parser) over Snip.Jq.Json values as lazy generators, and holds the
catalogue builtins are registered in. Part of the jq port behind `snip json`.

- `Engine/`: `JqCompiler` (parse and resolve names, jq's compile errors), `JqCompilation` (run),
  `JqInterpreter` (one method per node, found through a table by node type), `JqError` (a jq error
  value), scope, patterns, arithmetic, ordering and indexing. ADR-0116 records the semantics, ADR-0143 the evaluation model.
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
  Builtins libraries own (strings and regex, dates, `abs`). The path family's jq definitions (`del`,
  `paths`, `pick`, the entries and stream functions, BL-218) are here; they bind once
  Snip.Jq.Builtins.Paths registers `setpath` and `delpaths`. `JqCompiler` binds, before the
  program, each definition whose calls resolve against the intrinsics and the catalogue; one whose
  C builtin is missing is left out (so `sort_by/1 is not defined`). A builtin.jq definition another
  task ports goes in `JqPrelude.Source`, in builtin.jq's order. `last/1` (bytecoded in builtin.c)
  is an engine intrinsic; `_strindices` is in `Core/`.
- Evaluation model (ADR-0143, ADR-0412): each node makes a `JqGenerator<T>` that a `JqDriver<T>`
  steps on a heap stack (push, tail, recover for `try`/`label`), so recursive generators and calls
  in tail position run a million steps in constant space. A node that consumes a filter's outputs
  derives from `JqConsumingGenerator` (or uses `JqFlatMap`, `JqMappedOutputs`, `JqDrainedOutputs`) and
  awaits them; one `JqDriverStack` runs every driver, so no recursion grows the thread's stack. Never
  run a driver inside `Next`. `JqRunContext.GeneratorLimit` ends endless recursion (`JqStackExhausted`). Making a generator must evaluate
  nothing (wrap lookups and label numbering in `JqDeferredGenerator`); give a single output as
  `YieldLast` so a pipe after it runs as a tail. A C# iterator goes in
  `JqEnumeratedOutputs` only when it runs no filter between outputs: a `?//` recovers from errors raised
  downstream of its outputs (`JqGenerator.Recover`, ADR-0199), which an iterator cannot pass on.
- `Modules/` (BL-215, ADR-0146): jq's linker. `JqModuleLinker` reads, parses and links `import`, `include`,
  data imports and `~/.jq` through `IJqModuleFiles` (the host's disk seam) and `JqModuleSettings` (search
  path, origins, home); each exported function becomes a wrapper definition (`alias::name`) that
  rebuilds the module's own world; a module definition's undefined names are reported only when the
  program reaches it. `JqModuleBuiltins.Register` adds `modulemeta` and `get_search_list`,
  `get_prog_origin`, `get_jq_origin`. Engine hooks: `JqResolver.Calls`, `JqCompiler(catalogue,
  settings)`, the link in `JqCompilation`. `$__loc__` in a module still says `<top-level>`.
- Tests sit in the same folder of the test project.

- Cancellation (ADR-0439): the driver looks at every step. A builtin that walks into a value, or whose work grows faster than its
  input, derives from `JqCancellableBuiltin` and passes the token on. Nothing here may catch `OperationCanceledException`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
- Depth (ADR-0475): a walk into a value or along a path keeps its place on a heap stack, never the thread's, and stops with jq's
  error at `JqDepthLimit.Maximum`. `==` is `JqValueEquality` (`jv_equal`); ordering is `JqValueOrder` (`jv_cmp`); they differ.
  Both compare numbers through `JqNumberComparison`: two literals as exact decimals, anything computed as doubles.
