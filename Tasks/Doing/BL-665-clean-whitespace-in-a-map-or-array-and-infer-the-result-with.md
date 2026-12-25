---
id: BL-665
title: Clean whitespace in a map or array, and infer the result with -O, as mlr's clean_whitespace does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/WhitespaceFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/EncodingFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/String, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerValuesVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-665 — Clean whitespace in a map or array, and infer the result with -O, as mlr's clean_whitespace does

## Goal

`clean_whitespace`, `latin1_to_utf8` and `utf8_to_latin1`, and the verb `clean-whitespace`, answer a map, an array and `-O` as mlr 6.24.0 does.

## Context

Found in BL-632. Measured with mlr 6.24.0:

- `mlr --json clean-whitespace` on `{"b":{"c":"a  b"},"d":["a  b"]}` gives the strings `"{\n  \"c\": \"a  b\"\n}"` and `"[\"a  b\"]"`, the JSON text as `Mlrval.String()` writes it; snip gives `(error)` (ADR-0115). The function does the same.
- With `-O`, `typeof(clean_whitespace(" 010 "))` is `int`; without it `string`. snip infers without looking at `-O`.
- `latin1_to_utf8(["é"])` gives `["Ã©"]`: both Latin-1 functions go into maps and arrays. snip gives the collection back unchanged. The verbs of those names do not go into them, and already match.

BL-607 is about the same functions given a collection that holds a funct. ADR-0115 is to be brought up to date.

## Acceptance criteria

- [ ] Unit tests in Snip.Miller.Dsl.Functions.UnitTests pin each measured answer in Context.
- [ ] A differential test compares `--json clean-whitespace` on nested values, and `-O clean-whitespace then put` with `typeof`, with the pinned mlr 6.24.0.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: the verb goes over every field, so on nested JSON it replaces each map and array by `(error)`, where mlr keeps its text.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: d891feb9 42fc395e 73618814.
