# ADR-0097 — Miller's collections functions carry their own JSON codec, and MillerValue gains JSON null

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-191)

## Context

BL-191 ports Miller 6.24.0's collections DSL functions (`pkg/bifs/collections.go`, BSD-2-Clause).
`json_parse` and `json_stringify` need Miller's JSON decoding (Go's streaming `encoding/json`
decoder, `pkg/mlrval/mlrval_json.go`) and encoding (`mlrval_json.go`, `mlrmap_json.go`). The JSON
record reader and writer are being ported at the same time into `Snip.Miller.Formats` (BL-183),
which `Snip.Miller.Dsl.Functions` does not reference. `json_parse("null")` gives a value whose
`typeof` is `null` and which prints as `null`, a kind `MillerValue` had no way to hold. Measuring
the pinned mlr also showed `depth` of a collection holding an error stops mlr with
"Internal coding error detected at file collections.go line 34" (exit 1).

## Decision

- `Snip.Miller.Dsl.Functions` keeps its own JSON codec under `Collections/`
  (`MillerJsonDecoder`, `MillerJsonEncoder`), translated from Miller's Go source and measured on
  the pinned binary. This keeps BL-191 independent of BL-183 and adds no project reference; the
  JSON writer in `Snip.Miller.Formats` may later reuse it or keep its own.
- The decoder reads the first JSON value and ignores the rest, as Go's decoder does
  (`json_parse("1 2")` is 1, `json_parse("0x1F")` is 0); it caps nesting at Go's 10,000 levels,
  and gives error before the stack runs short.
- `MillerValueKind.Null` and `MillerValue.Null` are added to `Snip.Miller.Records` (appended, so no
  existing kind changes number): type name `null`, output text `null`, made only by reading JSON.
- `depth` gives error where mlr stops with an internal coding error, since a function cannot end
  the process; this is the only collections answer that differs from mlr.
- `unflatten` does not print mlr's stderr warning for a field name with an empty piece (`a..b`):
  the function context has no standard-error seam yet. The field is kept as a literal, as in mlr.

## Consequences

- Two JSON encoders may exist for a while in the Miller port; both are pinned by tests against
  the same measured output.
- Typing functions (BL-198) and the JSON reader (BL-183) can use `MillerValue.Null`.
