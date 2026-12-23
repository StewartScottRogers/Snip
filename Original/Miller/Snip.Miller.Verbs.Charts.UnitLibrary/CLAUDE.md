# Snip.Miller.Verbs.Charts.UnitLibrary

Verbs that draw or bin values as text. Part of the Miller port behind `snip data`. To port (BL-635): bar, histogram, sparkline.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233).
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer, and one line in `ChartsVerbCatalogue`.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. Every expected output
  in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
