# ADR-0084: Miller's DSL functions share one contract, a measured name table and injected seams

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-188)

## Context

`Snip.Miller.Dsl.Functions` holds Miller 6.24.0's 266 built-in functions. BL-174 split them into
one task per function class (BL-189 to BL-200), each run by a different lane, so every class
needs a fixed contract to build against and a place to register its functions where no other
lane edits. Some functions read the clock, time zones, the `TZ` value, the system or the file
system, and the higher-order functions call function literals the evaluator owns; ADR-0075 lets
this library reference only `Snip.Miller.Records`.

## Decision

- **Contract.** A function is a `MillerFunction` delegate over a `MillerFunctionCall`: the name,
  the `MillerValue` arguments, any function-literal arguments as `MillerFunctionCallback`
  delegates keyed by argument index (`TryGetCallback`), and a `MillerFunctionContext`.
- **Seams in the context.** An injected `TimeProvider`; `IMillerTimeZoneLookup` (a zone name to a
  `TimeZoneInfo`, or none, which is how the pinned Windows mlr behaves with no zone database);
  the `TZ` value as a settable property the evaluator keeps current (`--tz`, `ENV["TZ"]`
  assignments); `IMillerSystemRunner` for `system`, `exec` (`MillerProgramRequest`), `hostname`
  and `os`; and `IMillerFileStatusReader` for `stat`. `version` is Miller's own version text,
  not a system answer, so it is not in the runner.
- **Name table.** `MillerFunctionNameTable` lists every name `mlr help list-functions` gives,
  with its class and its arity from `mlr help usage-functions-by-class`, generated from the
  pinned binary's output. Arity kinds: fixed, one-of (Miller defines the function once per
  count), range (`sort`, 1-2) and variadic with a minimum (1 for `mapexcept` and `mapselect`,
  measured; 0 for the rest).
- **Measured errors.** Unknown name: `mlr: function name not found: <name>`. Fixed arity:
  `mlr: function <name> invoked with <n> argument(s); expected <k>` (singular for 1). One-of
  arity: `mlr: at CST BuildMultipleArityFunctionCallsiteNode: function name not found: <name>`.
  Range and variadic: `mlr: function <name> takes minimum argument count <m>; got <n>` and
  `... takes maximum argument count <m>; got <n>`. All exit 1.
- **Not yet ported** (superseded by BL-201). While the port was under way, a name in the table
  with no implementation resolved to `NotYetPorted`. Since BL-201 all 266 functions are
  implemented and that outcome is gone: a registry that holds no implementation of a name
  answers as Miller does for a name it lacks, `mlr: function name not found: <name>`.
- **Registrars.** One `internal static <Class>FunctionRegistrar.Register` per class folder,
  listed once in `MillerFunctionRegistrars.All`; `CreateRegistry` runs them all. A class task
  edits only its own folder.
- **Folder namespaces end in `Functions`** (`Snip.Miller.Dsl.Functions.MathFunctions`,
  `.SystemFunctions`): a namespace named `System`, `Math`, `String` or `Boolean` under
  `Snip.Miller.Dsl.Functions` would hide the BCL's `System` namespace and the `Math`, `String`
  and `Boolean` types throughout the library.

## Consequences

- Class tasks BL-189 to BL-200 run in parallel, each in its own folder, and the evaluator can
  report every unknown name and wrong count byte for byte before any function is ported.
- Default (real) implementations of the seams belong to the class that needs them (Time for
  the zone lookup, System for the runner and file status) or to the host.
