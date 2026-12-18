# Snip.Miller.Verbs.Stats.UnitLibrary

Statistics verbs: stats1, stats2, count, count-distinct, merge-fields, top, step. Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Every expected output is measured from the pinned mlr 6.24.0 on a DKVP fixture and pinned in the
  generated `<Verb>VerbTests.cs` files; never write an expected output by hand.
- `StatsVerbCatalogue.Registrations` is the contract with the wiring (BL-176): name, usage text,
  `ParseFlags`. Flag errors return `VerbParseOutcome`; run-time stops throw `VerbRuntimeException`
  carrying mlr's exact stderr and exit code (ADR-0132).
- Arithmetic goes through `MillerArithmetic` (Go's disposition tables, int overflow to float),
  ordering through `MillerCollation` (`mlrval.Cmp`), text of maps and arrays through
  `MillerValueText`. Use `GoMath.Exp`, `GoMath.Log` and `GoMath.PowThreeHalves`, never `Math.Exp`,
  `Math.Log` or `Math.Pow`: they differ from Go in the last digit.
- Regex errors are worded by `GoRegexErrorText`; add a mapping there when a new RE2 text is measured.
- Keep methods at cyclomatic complexity 10 as coverlet counts it (every `&&`, `||`, `?:`, `??`,
  `?.` and switch arm): prefer lookup tables to switches.
- Known differences from mlr are listed in ADR-0132; add any new one there.
