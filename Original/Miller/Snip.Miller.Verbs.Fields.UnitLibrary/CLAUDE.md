# Snip.Miller.Verbs.Fields.UnitLibrary

Verbs that choose, order, rename or complete a record's fields. Part of the Miller port behind `snip data`. To port (BL-631): altkv, regularize, sort-within-records, template, sparsify, remove-empty-columns, unspace, case.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233).
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer, and one line in `FieldsVerbCatalogue`.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. Every expected output
  in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
