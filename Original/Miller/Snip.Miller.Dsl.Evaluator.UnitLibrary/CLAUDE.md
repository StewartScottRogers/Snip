# Snip.Miller.Dsl.Evaluator.UnitLibrary

Evaluating Miller DSL programs over records, and the `put` and `filter` verbs that run them. Part
of the Miller port behind `snip data`, translated from mlr 6.24.0's `pkg/dsl/cst`, `pkg/runtime`,
`pkg/mlrval` (collections) and `pkg/transformers/put_or_filter.go` (BSD-2-Clause; attribution in
`Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md`). Decisions: ADR-0150.

## Layout
- Root: the public seams the host injects (`DslVerbEnvironment`: `IDslTextOutput`,
  `IDslEnvironmentVariables`, `IDslProgramFileReader`, `DslSeparators`) and `MillerDslException`.
- `Verbs/`: `DslVerbs.All` (`put`, `filter`) as `DslVerb` records; `DslVerbCommandLine` walks the
  flags, `DslVerbBuilder` parses, prints (`-v -p -E -d -D`), compiles and answers a `DslVerbParse`;
  `DslTransformer` is the `IRecordTransformer`. Help texts are measured (`PutUsage`, `FilterUsage`).
- `Compilation/`: `DslProgramValidator` (Go's `validate.go`), `DslCompiler` (partial, one file per
  family: expressions, calls, statements, loops, assignables), literal parsing.
- `Runtime/`: what a running program touches: `DslState`, `DslLocalStack`, `DslTypeGate`,
  `DslIndexing` (Go's `PutIndexed`/`RemoveIndexed`), `DslCollectionAccess`, the assignables,
  user functions and subroutines, loops. `DslEmitStatement` runs `emit`/`emitp` (Go's
  `emit_emitp.go`, quirks kept: `emit @a, $b` is lashed, indexed `emit` past the first name goes
  on as `emitp`); `DslCompiler.Emit` compiles the emit family. Emitted records go to
  `DslState.EmitRecord`, the verb's sink, ahead of the current record.

## Rules
- Compile to delegates (`DslEvaluable`, `DslExecutable`) through dictionaries keyed by node
  type; keep each method under the complexity gate by adding entries, not branches.
- Two kinds of runtime failure, as in Go: `DslRuntimeException` is a statement's returned `error`
  (assignments refused, non-boolean conditions, type gates); inside a `func` it makes the function
  return error, at top level it stops with `mlr: ` + message. `MillerDslException` is Go's
  `os.Exit(1)`: it is never caught by a function.
- Maps change in place; arrays never do: an indexed write returns the new array, which the caller
  stores back. Values bound to locals, fields and out-of-stream variables are deep copies.
- Built-in functions come from `Snip.Miller.Dsl.Functions`; this library only skips evaluation
  for the short-circuit operators and keeps `=~` captures.
- Not yet ported, and answered with `mlr: the DSL's <node> is not yet ported to snip.` or
  `option "-w" is not yet ported to snip`: tee/dump/edump, print and emit redirects,
  function literals, `-w -W -z`, main-flag passthrough, and the `at DSL expression line L column C`
  suffix of condition errors (the parser keeps no token positions). Each has a Backlog task.
- Every message and output is measured from the pinned mlr 6.24.0; the measured tests run whole
  programs through `DslRun` (DKVP in, DKVP out) and name mlr's answer.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
