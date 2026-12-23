# ADR-0268 — Miller's DSL functions walk nested values on the heap and share the verbs' value text

- **Status:** Accepted; amends ADR-0102, ADR-0103, ADR-0107 and ADR-0108
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-663)

## Context

Since BL-658 a value of any depth reaches the DSL. `depth`, `leafcount`, `flatten`, `unflatten`, `arrayify`, `==`,
`print`, `json_stringify`, `fmtnum`, `fmtifnum`, `min`, `max` and every function that takes a value's text called themselves once per
level, so a 40 KB input ended the process, and with it an API or MCP host, in a stack overflow, which .NET cannot catch.
`json_parse` gave an error past 10,000 levels; mlr 6.24.0 reads 100,000.

Four classes wrote the text, and three of them wrote `0x1F` in a map as it was read, where mlr writes `31`, and bytes without quotes.

mlr's time for the text grows with the cube of the depth: `string` of 5,000 nested arrays took it 391 seconds, for 50 million
characters. Its time for `min` and `max` doubles with each level.

## Decision

- **Every walk keeps its open maps and arrays on the heap.** `CollectionValues.CollectionsWithin` serves the walks where
  order does not matter, `OpenCollection` those where it does. `MapArrayifier` moved to `Snip.Miller.Records`, which the DSL and the record
  formats both reference, and `MillerValue.DeepCopy` can convert each scalar on the way, for `fmtnum` and `fmtifnum`.
- **The text is `MillerValueString`** (ADR-0265), in multi-line `json_stringify` too. `distinct_count`, `mode`, `antimode` and
  `sort` by text use its key, and `minlen` and `maxlen` its counted length, so their time and memory stay in line with the value's size.
- **`json_parse` has no limit of depth.**
- **`EveryFunction_DeepArgument_Returns` calls every function in the registry with a deep value on a small stack**, so a new
  function that recurses ends the test run.

## Consequences

- A text too long for .NET, from about 23,000 levels, stops the run with a message and exit 1 (ADR-0265).
- An absent inside a map or an array is still written `(absent)` where mlr stops (BL-607).
- The differential tests compare the functions that take the text at 200 levels, the others at 5,000, `min` and `max` at 10.
