# ADR-0138: Miller's stats verbs register by name, stop by exception, use Go's own Exp and Log, and keep four known differences

- Status: Accepted; what it says of .NET's regular expressions is replaced by ADR-0263
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-171)

## Context

BL-171 ported mlr 6.24.0's stats verbs (stats1, stats2, count, count-distinct, merge-fields, top,
step) into `Snip.Miller.Verbs.Stats`, translating `pkg/transformers` and its helpers at tag v6.24.0
(BSD-2-Clause). Every expected output was measured from the pinned binary on the same DKVP fixtures
and pinned in `Snip.Miller.Verbs.Stats.UnitTests` (314 measured cases). Four questions needed a
decision.

1. How BL-176's wiring finds the verbs and how a verb stops the run in mid-stream (stats2 meeting a
   value that is not a number, the eigensolver or Newton-Raphson not converging, an EWMA weight that
   is not a float, top with a negative count).
2. The last digit of skewness, logistic regression and its fit. Go's `math.Pow(x, 1.5)` is
   `Exp(0.5 * Log(x)) * x`, and on amd64 Go's `Exp` and `Log` are its own assembly (`archExp`,
   `archLog`), not the C library's. .NET's `Math.Exp` and `Math.Log` disagreed with mlr in the last
   place on 14% and 3% of 2,000 measured arguments.
3. Regex compile errors (`--fr`, `--gr`, merge-fields' `-r` and `-c`): Go's RE2 words them
   differently from .NET.
4. What mlr does that a .NET port cannot sensibly copy.

## Decision

- `StatsVerbCatalogue.Registrations` lists one `StatsVerbRegistration` per verb: its name, its usage
  text (measured from `mlr {verb} --help`, LF line ends) and `ParseFlags(arguments, verbIndex)`,
  which reads the verb's flags from the argument after the verb's name and stops before the first
  argument that is not a flag, or before `--` without taking it (ADR-0130). It answers a
  `VerbParseOutcome`: a transformer and the index after its flags, a help request (`-h`, `--help`:
  print the usage on standard output, exit 0), or mlr's exact error message without its final line
  feed and the exit code (1; 2 where Go panics on an int flag with no value).
- A transformer stops the run by throwing `VerbRuntimeException`, whose `StandardErrorText` is
  exactly what mlr writes (with or without a final line feed, as mlr does) and whose `ExitCode` is
  mlr's. mlr loses the records it had not yet written when it stops, so the wiring should write no
  records from a run that ends this way.
- `GoMath` ports Go's amd64 `archLog` and `archExp` step for step, `archExp` on its fused
  multiply-add path (the path taken on every processor with AVX2 and FMA, where the pinned binary
  was measured). With them all 2,000 measured arguments agree with mlr bit for bit. Square roots
  stay `Math.Sqrt`, which is exact in both.
- `GoRegexErrorText` words the parse errors .NET and RE2 share as RE2 does
  (`missing closing ): \`(\``, `unexpected )`, `missing closing ]`, nested and missing repetition
  operators, trailing backslash, invalid escape, reversed range, unsupported Perl syntax).

## Known differences

- A regex error .NET and RE2 do not share keeps .NET's wording after `mlr: error parsing regexp: `
  (for example `\pX`); a regex RE2 refuses and .NET accepts (`x{1001}`, `[[:foo:]]`) compiles.
- Go's panic is answered with its first line only (`panic: runtime error: ...`), exit 2, without
  the goroutine trace.
- `step -a shift_lead_n` and `slwin_m_n` with a count beyond 2^31 - 1 are refused while the flags
  are read; mlr takes them and runs out of memory sizing its window at the first record.
  `shift_lag_n`, `delta_n` and `ratio_n` take any 64-bit count, as mlr does.
- Two unreachable branches of Go's code are not kept: top's insertion search never settles on its
  low bound, and linreg-pca's fit never writes an empty value (with one point the eigensolver stops
  mlr first). The reasons are in comments beside the code.
- `stats2 -a linreg-pca` can differ in last digits, and answers finite data of large variance that mlr refuses
  (ADR-0276).

## Consequences

BL-176 enumerates `StatsVerbCatalogue.Registrations`, writes `VerbParseOutcome.ErrorMessage` plus a
line feed for a flag error, and catches `VerbRuntimeException` around the record stream. A future
port that needs Go's `Exp` or `Log` digits can follow `GoMath`.
