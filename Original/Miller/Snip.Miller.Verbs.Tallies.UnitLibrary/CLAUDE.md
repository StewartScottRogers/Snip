# Snip.Miller.Verbs.Tallies.UnitLibrary

Verbs that count, rank and weigh records. Part of the Miller port behind `snip data`. Ported: count-similar, fraction, rank, most-frequent, least-frequent, surv.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233).
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer, and one line in `TalliesVerbCatalogue`.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- Go's unstable `sort.Slice` and Miller's order across types come from the DSL's `sort` (ADR-0262), never from a sort of .NET's.
- `SurvivalCurve` is translated from statmodel (BSD 3-Clause), which mlr links; its notice is in `THIRD-PARTY-NOTICES.txt`.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. Every expected output
  in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
