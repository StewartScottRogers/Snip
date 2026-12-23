---
id: BL-633
title: Port Miller's nesting verbs: flatten, unflatten, json-parse and json-stringify
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Nesting.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Nesting.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonText.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Json/JsonTextTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNestingVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-633 — Port Miller's nesting verbs: flatten, unflatten, json-parse and json-stringify

## Goal

The four verbs that turn maps and arrays into flat fields or JSON text, and back, answer as mlr 6.24.0 does.

## Context

See ADR-0233: this family alone may reference `Snip.Miller.Formats`. `Flatten/RecordFlattener` and `RecordUnflattener` are public there. `JsonValueParser` and `JsonValueWriter` are internal, so add one small public class, `Json/JsonText.cs`, that parses one JSON value and writes one, single-line or multi-line. Upstream: `pkg/transformers/{flatten,unflatten,json_parse,json_stringify}.go`.

- `json-parse` on text that is not JSON gives `(error)`, exit 0; with `-k` it keeps the text.
- `flatten -s :` overrides `--flatsep`. Measure how each verb meets auto-flatten and auto-unflatten at the end of the chain, and what `unflatten` does with empty maps and `a.1`.
- Security: `json-parse` parses data. Measure mlr on deeply nested input (`[` 100,000 times) and never let Snip overflow its stack, which .NET cannot catch.

## Acceptance criteria

- [ ] For each of the four verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerNestingVerbsDifferentialTests`.
- [ ] `flatten` and `unflatten` match mlr with `-f`, `-s` and `--flatsep`, to JSON and to CSV output.
- [ ] `json-parse` with and without `-k` matches mlr on numbers, maps, arrays, `null`, an empty value and broken JSON; `json-stringify --jvstack` matches it too.
- [ ] A unit test gives `json-parse` 100,000 opening brackets and gets an answer, not a crash.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Nesting.UnitLibrary,Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f6e27c07 b927e961 52c9317b 429622a9 cf825882.
