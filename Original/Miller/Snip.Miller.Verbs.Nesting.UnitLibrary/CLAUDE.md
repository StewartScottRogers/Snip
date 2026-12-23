# Snip.Miller.Verbs.Nesting.UnitLibrary

Verbs that turn nested values into flat fields or JSON text, and back. Part of the Miller port behind `snip data`. Ported: flatten, unflatten, json-parse, json-stringify.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts`, and alone among the verb families `Snip.Miller.Formats`, for flattening and JSON (ADR-0233).
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer, and one line in `NestingVerbCatalogue`.
  Nothing outside this library and its tests changes for a new verb, but its own differential test class in `Conformance/Miller`.
- `Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md` says what a verb is written against.
- `json-parse` reads untrusted text, so nothing here or in `Snip.Miller.Formats` may call itself once per level of a value:
  keep the open maps and arrays on the heap. The unit tests nest 100,000 deep.
- Miller is BSD 2-Clause (ADR-0003): its `pkg/transformers` at v6.24.0 may be read and translated. Every expected output
  in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
