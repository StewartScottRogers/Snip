# Snip.Miller.Verbs.Stats.UnitLibrary

Statistics verbs: stats1, stats2, count, count-distinct, merge-fields, top, step. Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Every expected output is measured from the pinned mlr 6.24.0 on a DKVP fixture and pinned in the
  generated `<Verb>VerbTests.cs` files; never write an expected output by hand.
- `StatsVerbCatalogue.Registrations` is the contract with the wiring (BL-176): name, usage text,
  `ParseFlags`. Flag errors return `VerbParseOutcome`; run-time stops throw `VerbRuntimeException`
  carrying mlr's exact stderr and exit code (ADR-0138).
- Arithmetic goes through `MillerArithmetic` (Go's disposition tables, int overflow to float),
  ordering through `MillerCollation` (`mlrval.Cmp`), text of maps and arrays through
  `MillerValueString` (in `Snip.Miller.Records`). Use `GoMath.Exp`, `GoMath.Log` and `GoMath.PowThreeHalves`, never `Math.Exp`,
  `Math.Log` or `Math.Pow`: they differ from Go in the last digit.
- Field-name regexes compile with `CompiledGoRegex`, which gives Go's error texts (ADR-0263).
- Keep methods at cyclomatic complexity 10 as coverlet counts it (every `&&`, `||`, `?:`, `??`,
  `?.` and switch arm): prefer lookup tables to switches.
- Known differences from mlr are listed in ADR-0138; add any new one there.
- A verb that holds a record emits it with the context it was read with (ADR-0240).
