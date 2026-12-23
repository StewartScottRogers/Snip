# Snip.Miller.Verbs.Values.UnitLibrary

Verbs that rewrite field values. Part of the Miller port behind `snip data`: sub, gsub, ssub, clean-whitespace, format-values, sec2gmtdate, latin1-to-utf8, utf8-to-latin1.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233).
- A verb is `<Verb>Verb.cs`, or shares a file with its kin (`SubstitutionVerbs`, `Latin1Verbs`): flags, usage, entry, and one line in `ValuesVerbCatalogue`.
  `FieldValueTransformer` and `FieldNameTransformer` do the work on records.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- What a verb does to a value is the DSL function's, through `VerbSurroundings.FindFunction`. Only `format-values`' formats for text
  (`GoTextFormat`) have no DSL function behind them.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. Every expected output
  in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
