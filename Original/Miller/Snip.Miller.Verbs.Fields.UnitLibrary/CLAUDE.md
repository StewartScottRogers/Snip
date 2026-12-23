# Snip.Miller.Verbs.Fields.UnitLibrary

Verbs that choose, order, rename or complete a record's fields. Part of the Miller port behind `snip data`. Ported: altkv, case, regularize, remove-empty-columns, sort-within-records, sparsify, template, unspace.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233).
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer, and one line in `FieldsVerbCatalogue`.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- `GoStableSort`, `NaturalOrder` and `Utf8Ordinal` are compiled from `Snip.Miller.Verbs.Reshape.UnitLibrary`'s folder, and their
  tests from its test project: change them there (ADR-0258).
- `LetterCase` changes letter case as Go does, from its own Unicode 15.0.0 tables; never use .NET's `ToUpperInvariant` here.
  `CaseClassRuns`, `SimpleCaseRanges` and `SpecialCaseMappings` are generated data: do not edit them by hand (ADR-0258).
- A record's maps can be nested as deep as the input likes: walk them with a stack of your own, not by recursion.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. The word rules and tables of
  `LetterCase` come from golang.org/x/text v0.44.0 and the header reader of `template` from Miller's `pkg/go-csv`, both BSD-3-Clause;
  their notices are in `THIRD-PARTY-NOTICES.txt`. Every expected output in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
