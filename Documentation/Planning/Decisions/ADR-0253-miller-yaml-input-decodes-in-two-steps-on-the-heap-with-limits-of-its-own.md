# ADR-0253: Miller's YAML input decodes in two steps on the heap, with limits of its own beside mlr's

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-625)

## Context

mlr 6.24.0 decodes a YAML document twice: its YAML library makes Go maps, which have no order, and `mlrval_yaml.go` then
walks the document's nodes again to put the keys in order. The two do not always agree: keys merged by `<<` among text keys
keep their written text (`0x1F`) but are looked up by their value (`31`), and so come last, sorted. The input is untrusted, and both
steps recurse. The YAML parser (BL-624) wants bytes, while a Miller reader is given a `TextReader`.

## Decision

- **Both steps are ported as they are** (`YamlNodeDecoder`, then `YamlRecordValueBuilder` with `YamlFieldOrder`), so the odd cases match.
- **`NestedSteps` runs them with their open calls on the heap.** The code reads like the recursion it replaces.
- **mlr's alias limit counts every node before it is decoded**, so nothing is built from an alias past the limit.
- **Snip has no limit of its own on depth, since BL-667.** A record nests as deeply as the parser reads, 10,000 levels of one style, as in
  mlr, and aliases can make it deeper. Snip first stopped at 1,000 levels, because flattening and the JSON writer used the call stack for
  each level. Every verb, writer and DSL function now keeps its open values on the heap, or goes on on a fresh stack (ADR-0254) and then
  stops with an error. Their tests hold values of 10,000 to 100,000 levels, those of YAML input and of the DSL functions on a 256 KB stack.
- **Snip adds limits where mlr has none:**
  - 2^30 characters of scalars reached through aliases, in one input. mlr counts nodes, not their length.
  - 2^22 keys put in order beyond the nodes decoded. mlr overflows its stack on a merge that only gives an order and contains itself.
  - 2^24 characters in an error that lists repeated keys or shows a key. A key repeated n times gives n²/2 lines.
- **The reader takes the bytes from `StreamReader.BaseStream`** when the input is a UTF-8 `StreamReader` that nothing has read, as
  the console and `MillerDiskFiles` give it. Any other reader's text is encoded as UTF-8. No interface changes.
- **Records are held until a batch is full**, because mlr loses the batch in hand when it meets an error.

## Consequences

- Where mlr picks at random between two keys that print the same (`1` and a merged `"1"`), Snip takes the mapping's own key, and
  otherwise the last. `0.0` and `-0.0` as keys of one mapping stay two fields; mlr keeps the later.
- An offset that is the computer's own time zone is not named (BL-668).
- The code from the YAML library is under Apache-2.0, as in `Snip.Miller.Yaml`, whose `Licences` folder holds the text.
