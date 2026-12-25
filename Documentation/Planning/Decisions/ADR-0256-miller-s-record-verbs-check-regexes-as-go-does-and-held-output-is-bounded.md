# ADR-0256: Miller's grep checks its regex with the separators' Go syntax reader and never backtracks, and held output is bounded

- Status: Accepted; its regex engine and error texts replaced by ADR-0263; how output is held amended by ADR-0446
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-630)

## Context

BL-630 ports `tac`, `group-by`, `group-like`, `decimate`, `gap`, `grep`, `repeat`, `skip-trivial-records` and `check` into
`Snip.Miller.Verbs.Records` (ADR-0233). Two of them take untrusted input that can ask for unbounded work:

- `grep` runs a regex over every record. Go's `regexp` takes linear time; a .NET regex backtracks by default. mlr also
  quotes Go's parse error (``mlr grep: invalid regex "(": error parsing regexp: missing closing ): `(` ``).
- `repeat -f` takes its count from the data. Sending each copy on before the next is made is not enough: the run holds
  its output until 500 input records are read, so one record with a count of 1,000,000,000 would fill memory.

## Decision

- **`grep` compiles with `RegexOptions.NonBacktracking`.** Go has no lookaround and no backreferences, which are what that
  engine lacks.
- **`Snip.Miller.Verbs.Records` references `Snip.Miller.Formats`** for `GoRegexSyntax`, which already refuses what Go
  refuses in Go's words for the separator flags. This is a third exception to ADR-0233's rule, taken over writing
  another table of .NET errors. BL-490 replaces it with the shared Go regex reader, and the reference then goes.
- **`MillerOutput` writes what it holds once it reaches 16 Mi characters**, though the batch goes on. mlr holds the
  whole batch.

## Consequences

- `snip data repeat -f` streams to a format that streams. A verb or format that must hold records (`tac`, PPRINT) still
  holds them all, as in mlr.
- A run that stops at a fatal error loses the batch in flight, as in mlr, unless that batch had already made 16 Mi
  characters of output: those are written.
- Until BL-490, `grep` refuses what Go takes and .NET does not (`\p{Greek}`, `\Q`), and reads `[[:alpha:]]`, `\d`, `\w` and
  `$` as .NET does, like the other regexes of `snip data`.
