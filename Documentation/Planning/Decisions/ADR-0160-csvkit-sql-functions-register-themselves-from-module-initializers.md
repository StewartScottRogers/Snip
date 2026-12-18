# ADR-0160 — Snip.Csvkit.Sql's functions register themselves from module initializers

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-338)

## Context

ADR-0153 builds SQLite's scalar, aggregate and date/time functions by hand in `Snip.Csvkit.Sql.UnitLibrary`, one
function per file, so the function tasks (text, numeric, date) run in parallel lanes. A central list of functions
would be one file every one of those tasks edits. Reflection over the assembly's types would find them without a
list, but it is not trim- or Native-AOT-safe, and every production project is AOT-compatible.

## Decision

- `Functions/Registry` holds `IScalarFunction` (`Name`, `ArgumentCount`, `Invoke`), `IAggregateFunction` (`Name`,
  `ArgumentCount`, `Start` returning an `ISqlAggregateAccumulator` with `Step` and `Finish`) and `SqlFunctionRegistry`,
  which finds a function by name, without regard to ASCII case, and argument count, preferring a fixed count to
  `AnyArgumentCount` (-1). Adding the same name and count twice throws, so two files claiming one function fail fast.
- Each function's file holds a `[ModuleInitializer]` method that adds it to `SqlFunctionRegistry.BuiltIn`. The runtime
  runs every module initializer of an assembly before any of its code runs, with no reflection, under Native AOT too.
  No central list exists; `Snip.Csvkit.Sql.UnitTests/Functions/Registry/RegistryProbeFunction.cs` proves it.
- The registry only stores and finds. SQLite's error texts for an unknown name or a wrong argument count belong to the
  evaluator, which can tell the two apart with `HasName`.

## Consequences

- A function task adds one file and its tests and touches nothing shared.
- `BuiltIn` is process-wide state filled at assembly load; tests that need an isolated registry create their own.
- CA2255 flags `[ModuleInitializer]` in a library (warnings are errors), so each function's `Register` carries
  `[SuppressMessage("Usage", "CA2255")]` citing this ADR; the rule warns against library initializers with side effects a
  host does not expect, and filling `BuiltIn` is this library's own state (BL-318).
