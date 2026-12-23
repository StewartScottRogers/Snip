---
id: BL-633
title: Port Miller's nesting verbs: flatten, unflatten, json-parse and json-stringify
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/VerbSurroundings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerWriterSink.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/FamilyVerbSurroundings.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Verbs.Nesting.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Nesting.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNestingVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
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

- [x] For each of the four verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerNestingVerbsDifferentialTests`.
- [x] `flatten` and `unflatten` match mlr with `-f`, `-s` and `--flatsep`, to JSON and to CSV output.
- [x] `json-parse` with and without `-k` matches mlr on numbers, maps, arrays, `null`, an empty value and broken JSON; `json-stringify --jvstack` matches it too.
- [x] A unit test gives `json-parse` 100,000 opening brackets and gets an answer, not a crash.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Nesting.UnitLibrary,Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Touches widened: `flatten -f` and `unflatten -f` needed members of `RecordFlattener` and `RecordUnflattener`, `json-parse` an inference function in `JsonValueParser`, and bytes were written unquoted by `JsonValueWriter`.
- The verb contract is wider by one optional member, `VerbSurroundings.WarnedUnflattenNames`: mlr warns about a name `unflatten` cannot split once a run, whether a verb or the auto-unflatten meets it, so `MillerRun`, `MillerOutput`, `MillerWriterSink`, `MillerVerbSeams` and `FamilyVerbSurroundings` share one set.
- Measured: `json-parse` reads the first JSON value and ignores what follows (`0x1F` gives 0); `flatten -s ""` is `--flatsep`; `unflatten -f a` on `a.=1` stops with an internal coding error, exit 1. With 100,000 opening brackets mlr gives `(error)`, exit 0; with 100,000 nested arrays it parses them, and so does snip.
- `-S` and `-A` are not ported for any verb: BL-672.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f6e27c07 b927e961 52c9317b 429622a9 cf825882.
- 2026-12-23: Doing -> Done. snip data flatten, unflatten, json-parse and json-stringify answer as mlr 6.24.0, on values nested 100,000 deep too.
