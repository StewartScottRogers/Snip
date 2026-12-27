# ADR-0483: The rewriting of lazy repetitions of what can match no text is shared, and snip csv uses it

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-970)

## Context

ADR-0449 has .NET 10's fault: in a lazy repetition of what can match no text the engine that backtracks loses count. `snip csv csvgrep -r '(?>(?:-*)+?-)x'` ended
with an unhandled `IndexOutOfRangeException`. ADR-0449's way of writing such a repetition was part of `snip json`'s translator, and a port cannot use another's code.

## Decision

1. `Shared/DotNetRegex` has `LazyRepetitionRewriter` and `EmptyMatchTracker` (which was `JqEmptyMatchTracker`). `Rewrite` rewrites a whole .NET expression;
   `AppendRepetition` rewrites one repetition, for `snip json`, which writes its expression piece by piece.
2. `PythonRegex.Compile` compiles the translation, then rewrites it, so that the rewriter reads only what .NET takes.
3. csvgrep makes no error of an exception .NET throws while matching, as `snip json` does: none was thrown once rewritten.

## Consequences

- Measured on .NET 10.0.16 with 40,000 random Python patterns (seeds 970 and 971), against a model of how CPython's engine repeats, written for the measurement,
  as CPython has no release binary to run. The counts are in BL-970's notes. No answer was right before the rewriting and wrong after it.
- A pattern can still backtrack without end, as it can in CPython, and some that .NET answered before the rewriting now run that long. Those were among the
  patterns the model gave up on too.
- A greedy repetition of what can match no text can still give another answer than CPython, such as `(?>-*)*-`. `KnownDifferences.txt` has it.
- `Rewrite` does not read `(?#` comments, which the translation leaves out.
