# Snip.Miller.Verbs.Records.UnitLibrary

Verbs that make, pass, drop, repeat or reorder whole records. Part of the Miller port behind `snip data`. Ported: check, decimate, gap, grep, group-by, group-like, repeat, seqgen, skip-trivial-records, tac.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233), and `Snip.Miller.Formats` for `GoRegexSyntax`
  alone, which `grep` checks its regex with (ADR-0256).
- The data is untrusted: `grep` must not backtrack, and `repeat` makes each copy only when the one before it has gone on.
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer, which verbs may share, and one line in `RecordsVerbCatalogue`.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. Every expected output
  in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
