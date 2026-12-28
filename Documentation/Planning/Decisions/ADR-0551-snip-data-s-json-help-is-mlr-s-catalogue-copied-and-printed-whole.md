# ADR-0551 — snip data's JSON help is mlr's catalogue, copied and printed whole

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-696)

## Context

`mlr help --as-json`, or any `mlr help` with `MLR_HELP_JSON` set, prints JSON: a catalogue of mlr's verbs, DSL functions, main
flags and keywords, entries of it, or with `--index` their names and summaries. Its verb options and examples are in no other
help text. The catalogue lists `--zstdin`, which snip does not yet honour, and ADR-0269 has `help flags` stop before such a flag.

## Decision

- The pinned mlr's two documents, the catalogue and the index, are embedded as they were printed
  (`Snip.Miller.Help`, `Assets/Catalog.json` and `CatalogIndex.json`). Entries asked for by name are cut out of the catalogue's
  text, so snip encodes no JSON of its own.
- The catalogue is printed whole, `--zstdin` included. It is one document a program reads as Miller's surface, and cutting it
  short would leave it unreadable. A run that uses the flag still answers not yet ported, exit 2.
- `MLR_HELP_JSON` is read through `UserSettingsGate` (ADR-0440).

## Consequences

- A change of the pinned mlr means copying both documents again. The differential tests and the pinned hashes notice it.
- `snip --ai-help` says the catalogue is mlr's and also lists what is not yet ported.
