# ADR-0106: jq's evaluator runs the syntax tree as lazy generators, with break as an error value

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-243)

## Context

`Snip.Jq.Evaluator` (ADR-0081) runs a program parsed by `Snip.Jq.Parser` over `Snip.Jq.Json`
values. jq-1.8.2 compiles to bytecode with backtracking; snip needs the same outputs, in the same
order, with the same error text and exit codes. Measured with the pinned jq-1.8.2 binary before
any test pinned them:

- A C function's arguments (and so every arithmetic and comparison operator) are combined with
  the last argument varying slowest: `[(1,2) + (10,20)]` is `[11,12,21,22]`; string
  interpolation does the same (`"\(1,2)-\(3,4)"` gives `1-3`, `2-3`, `1-4`, `2-4`), while object
  construction varies its first entry slowest and `.[k]` its key slowest.
- `break $l` raises the error value `{"__jq": n}`, n the label's run-time number: `try` catches it
  (`[label $f | try (1, break $f) catch .]` is `[1,{"__jq":0}]`), and re-raising it reaches the label.
- `a // b` does not suppress errors raised by `a` (`[(null, error("x")) // 5]` raises `x`).
- `input` with no input left raises the string `"break"`.
- A type error describes each value as `kind (json)`, the JSON cut to its first 25 bytes and `...`
  when longer than 29 bytes.
- An undefined function, variable or label is a compile error (exit 3) rendered by the parser's
  error renderer, all of them in program order, then `jq: N compile error(s)`.

## Decision

- **Lazy generators.** Every node evaluates to an `IEnumerable<JqValue>` produced lazily; a jq
  error is the exception `JqError` carrying the raised value. `try` and `?` catch only errors raised
  while their body produces a value, so errors raised downstream of an output pass through, as in
  jq-1.8.2. Dispatch is a table from node type to method, which keeps each method within the
  complexity gate and lets BL-239 add path-mode nodes without editing a switch.
- **Closures and scope.** An immutable scope chain holds variables, functions (with the scope they
  were defined in) and labels; a filter argument is a closure over the caller's scope, a `$name`
  parameter binds both `name/0` and `$name`, value parameters combine first-slowest.
- **break is a jq error**, `{"__jq": n}`, numbered per run as jq does, so the measured `try`
  behaviour follows with no special case.
- **Compile-time resolution** (`JqCompiler`) checks every call, variable and label against the
  scope, the engine's intrinsics, the catalogue and the host's global variables, before any run.
- **Intrinsics.** The engine itself defines only `empty`, `error/0`, `error/1`, `input` and
  `inputs`, which the language and the host's input source need; every other builtin is registered
  through `IJqBuiltin` in a `JqBuiltinCatalogue` (BL-240, BL-241 and the Builtins libraries).
- **Formats.** `@text` and `@json` are built in; any other `@name` calls the catalogue's
  `format/1` with the name, and raises `name is not a valid format` when none is registered.
- **Not yet ported.** A node the engine has no evaluator for (assignment, BL-239) raises a jq error
  saying it is not yet ported, rather than a wrong answer.

## Consequences

The evaluator's answers are measured, not assumed. Deep recursion in a jq program uses the C#
stack, so a very deep recursion can overflow where jq would not; a later task can move the hot
paths to an explicit stack if a measured case needs it.
