# Snip.Miller.Dsl.Evaluator.UnitLibrary

Evaluating Miller DSL programs over records, and the `put` and `filter` verbs that run them. Part
of the Miller port behind `snip data`, translated from mlr 6.24.0's `pkg/dsl/cst`, `pkg/runtime`,
`pkg/mlrval` (collections) and `pkg/transformers/put_or_filter.go` (BSD-2-Clause; attribution in
`Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md`). Decisions: ADR-0150.

## Layout
- Root: the public seams the host injects (`DslVerbEnvironment`: `IDslTextOutput`,
  `IDslEnvironmentVariables`, `IDslProgramFileReader`, `DslSeparators`, and `DslRedirectSeams`:
  `IDslOutputFiles`, `IDslOutputPipes`, `IDslRecordWriters` making `IDslRecordWriter`s) and
  `MillerDslException`. The real files, commands and writers belong to `MillerCommand` (ADR-0164).
- `Verbs/`: `DslVerbs.All` (`put`, `filter`) as `DslVerb` records; `DslVerbCommandLine` walks the
  flags, `DslVerbBuilder` parses, prints (`-v -p -E -d -D`), compiles and answers a `DslVerbParse`;
  `DslTransformer` is the `IRecordTransformer`. Help texts are measured (`PutUsage`, `FilterUsage`).
- `Compilation/`: `DslCompiler` (partial, one file per family: expressions, calls, statements,
  loops, assignables), literal parsing. `Ingest` first runs `DslProgramValidator` (Go's
  `validate.go`), which is in `Snip.Miller.Dsl.Parser`.
- `Runtime/`: what a running program touches: `DslState`, `DslLocalStack`, `DslTypeGate`,
  `DslIndexing` (Go's `PutIndexed`/`RemoveIndexed`), `DslCollectionAccess`, the assignables,
  user functions and subroutines, loops. `DslEmitStatement` runs `emit`/`emitp` (Go's
  `emit_emitp.go`, quirks kept: `emit @a, $b` is lashed, indexed `emit` past the first name goes
  on as `emitp`); `DslCompiler.Emit` compiles the emit family. Emitted records go to
  `DslState.EmitRecord`, the verb's sink, ahead of the current record.
- Redirects (ADR-0164): `DslCompiler.Redirects` compiles print, dump, edump, tee and every `> >> |`.
  Each redirected statement owns a `DslOutputHandlerManager` (Go's `MultiOutputHandlerManager`): one
  `DslOutputHandler` per target name, opened at its first write, a record writer made at its first
  record, all closed at end of stream in compile order (`DslProgram.CloseOutputHandlers`). One that
  fails stops none of the other files and commands (ADR-0359). print/dump
  `> stdout|stderr` behave as unredirected; tee/emit to stdout/stderr buffer until end of stream.
  A redirected emit swaps `DslState.RecordSink` for a `DslRedirectedRecordSink`; emit and emitp
  flatten for non-JSON writers, tee and emitf never. put's unknown flags go to
  `IDslRecordWriters.ParseWriterFlag` (main writer flags such as `--ojson`).

## Rules
- Compile to delegates (`DslEvaluable`, `DslExecutable`) through dictionaries keyed by node
  type; keep each method under the complexity gate by adding entries, not branches.
- No recursion may overflow the stack, which would end the host (ADR-0254): `CompileExpression` and
  `CompileStatement` compile through `DslCallStack.Run` and make every 16th level of nesting check the
  stack when it runs; user functions and subroutines check at each call; a walk over a nested value
  makes its recursive call through it. `DslNestingTooDeepException` stops the build or the run.
- Two kinds of runtime failure, as in Go: `DslRuntimeException` is a statement's returned `error`
  (assignments refused, non-boolean conditions, type gates); inside a `func` it makes the function
  return error, at top level it stops with `mlr: ` + message. `MillerDslException` is Go's
  `os.Exit(1)`: it is never caught by a function. `IDslRecordWriters.Create` also throws it, with
  `ExitCode` 2, for a format snip has not ported yet; a `FormatException` there is mlr's own error.
- Maps change in place; arrays never do: an indexed write returns the new array, which the caller
  stores back. Values bound to locals, fields and out-of-stream variables are deep copies.
- Built-in functions come from `Snip.Miller.Dsl.Functions`; this library only skips evaluation
  for the short-circuit operators and keeps `=~` captures.
- Funct values (ADR-0150): a function literal compiles to a `DslUserFunction` (named by the
  environment's shared `DslFunctionLiteralNames` before its body compiles) held in a `MillerValue`
  of kind `Function`; a literal's call pushes a frame, not a frame set, so it sees its caller's
  locals. A local read falls back to the named function of that name; `f(...)` tries the named
  function, then a local holding a funct. `DslFunctValueArguments` hands functs to built-ins as
  they are and as callbacks, and checks a higher-order
  function's arity first, as Go's `getHOFSpace`.
- Conditions that are not boolean end with Go's ` at DSL expression line L column C`
  (`DslCompiler.LocationOf`, the condition node's position from the parser).
- `-w`/`-W` run `DslLocalVariableWarnings` (Go's `warn.go`) between each string's checks and its
  compilation; as in Go only the last string that reached its checks counts for `-W`, and
  `DslVerbBuilder.Conclude` keeps Go's order: `--explain`, fatal warnings (stdout `mlr: Exiting due
  to warnings treated as fatal.`, exit 1), `-X`, then the build's failure. A typed func/subr
  parameter stops `-w` with Go's `Internal coding error detected at file warn.go line 216`
  (`DslInternalCodingErrorException`, exit 1 even with `-X`), as mlr 6.24.0 does.
- `-z` sets `DslState.StrictMode`; each read Go passes through `StrictModeCheck` calls
  `DslState.AbsentRead`, which stops at once (`MillerDslException`, the batch of output lost).
  Where mlr panics (`$[[n]]` with no record) snip reads an empty record, so `-z` names `$[[n]]`.
- Every message and output is measured from the pinned mlr 6.24.0; the measured tests run whole
  programs through `DslRun` (DKVP in, DKVP out) and name mlr's answer.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
