# Snip.Miller.Verbs.Reshape.UnitLibrary

Reshaping verbs: reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt. Part of the Miller port behind `snip data`.

- References `Snip.Miller.Records` and no other Miller part (ADR-0075).
- The wiring finds each verb in `ReshapeVerbCatalogue.Verbs` (one line per verb): name, measured
  `--help` text, and a parser giving a `VerbParseResult` that constructs the transformer in a second
  step, as mlr parses every verb before constructing any (ADR-0126).
- Each verb is `<Verb>Verb.cs` (flags, usage, entry) plus its transformer(s), translated from
  Miller's `pkg/transformers` at v6.24.0. Every expected record, type and message in the tests was
  measured on the pinned mlr 6.24.0; `Fixtures.cs` holds the inputs.
- Text a verb makes is a string value, never inferred (Go's `mlrval.FromString`).
- Known differences (one field per name, Go's panics, extreme times) are listed in ADR-0126.
- A verb that holds a record emits it with the context it was read with (ADR-0240).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
