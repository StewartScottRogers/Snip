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
- A new or changed function gives an error through `MillerError`, with the name and the wording mlr prints with `-x`. Still without a reason: strings
  (except `.`), encodings, hashes, collections, statistics, higher-order, times, number formats, split and join, and failed commands (ADR-0374).

## Nested values (ADR-0268)
- Values come from untrusted input and nest to any depth. A method that calls itself once per level ends the process in a
  stack overflow, which nothing can catch: walk with `CollectionValues.CollectionsWithin` or a stack of `OpenCollection`.
  `EveryFunction_DeepArgument_Returns` calls every registered function with a deep value.
- A value's text is `MillerValueText.Format` for output. To group, order or measure values use `MillerValueText.ToSortKey` or
  `MillerValueString.KeyOf` and `CodePointLengthOf`: the text itself grows with the square of the depth.
