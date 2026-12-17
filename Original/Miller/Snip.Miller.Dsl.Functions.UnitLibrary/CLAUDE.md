# Snip.Miller.Dsl.Functions.UnitLibrary

Miller DSL built-in functions. Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Layout (ADR-0084)
- The contract (`MillerFunction`, `MillerFunctionCall`, `MillerFunctionContext` and its seams),
  the name table and the registry sit at the root. Never edit `MillerFunctionNameTable.cs` by
  hand: it is Miller 6.24.0's measured `mlr help usage-functions-by-class` output.
- One folder per function class, each with its `<Class>FunctionRegistrar.cs`; a class's
  functions go in its own folder (one file per function or small family) and are registered
  there. Folder namespaces end in `Functions` (`...Functions.MathFunctions`) so they never hide
  `System`, `Math`, `String` or `Boolean`.
- Never start a process, read the clock or the disk directly: go through the context's seams.
