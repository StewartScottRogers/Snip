# ADR-0074: Miller's parts share one records library, Snip.Miller.Records

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-027)

## Context

The Miller port (`snip data`) has nine part libraries in `Original/Miller/`: Options, Formats,
Verbs.Basic, Verbs.Join, Verbs.Reshape, Verbs.Stats, Dsl.Parser, Dsl.Functions and Dsl.Evaluator.
Formats read and write records, every verb transforms a stream of them, and the DSL reads and
assigns their fields and calls functions on their values. At intake none of the parts references
another, so there was no type they could all pass records and values through. Miller's values are
typed and inferred from text (int, float, boolean, string, map, array, absent, empty), and Miller
prints a number as it read it unless arithmetic made it, so the value type carries both.

## Decision

- A new part library, `Original/Miller/Snip.Miller.Records.UnitLibrary` (with its
  `.UnitTests`), holds what every other part passes around: Miller's value type with inference
  from text and Miller's number output, the ordered record (field names in insertion order,
  rename and remove in place), and the record-transformer contract a verb implements (one call per
  record, one at end of stream, records out through a sink), with the context a verb sees
  (NR, FNR, FILENAME, M_PI and the rest).
- Every other Miller part references `Snip.Miller.Records` and no other part, except that
  `Snip.Miller.Dsl.Evaluator` references `Snip.Miller.Dsl.Parser` (the syntax tree) and
  `Snip.Miller.Dsl.Functions` (the built-ins), and `Snip.Miller.UnitLibrary` references all of
  them to wire the command.
- `put` and `filter` are record transformers in `Snip.Miller.Dsl.Evaluator`; `join` reads its
  left file through an injected record source, so `Snip.Miller.Verbs.Join` does not reference
  `Snip.Miller.Formats`.

## Consequences

- The Records task lands first; the eight other part tasks then run in parallel, each touching only
  its own projects and adding the one project reference.
- This is one upstream's own library, inside `Original/Miller/`, so ADR-0004 is unaffected.
