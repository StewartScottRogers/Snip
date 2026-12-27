---
id: BL-873
title: Keep the fields flatten made when it is snip data's last verb and the output is JSON
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerWriterSink.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNestingVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-873 — Keep the fields flatten made when it is snip data's last verb and the output is JSON

## Goal

When `flatten` is the last verb of the chain, `snip data` writes the flattened fields as they are in JSON, JSON Lines and YAML, as mlr 6.24.0 does.

## Context

Found by BL-688. With input that is not JSON and output that is, records are unflattened just before they are written. mlr leaves that out when the last verb is `flatten`; snip does it always, so the verb has no effect. Measured:

- `mlr -n --icsv --ojsonl put 'end{emit1 {"a":{"b":1}}}' then flatten` gives `{"a.b": 1}`, and snip `{"a": {"b": 1}}`. So do `then flatten -f a` and `then cat then flatten`, and `--oyaml` gives `- a.b: 1`.
- A name with a dot that `flatten` did not make stays too: `put 'end{emit1 {"a.b":1}}' then flatten` gives `{"a.b": 1}`.
- With any other verb last, `then flatten then cat` for one, both programs unflatten.

`MillerWriterSink` decides on unflattening, and knows the options but not the chain.

## Acceptance criteria

- [x] A differential test runs each command in Context with JSON, JSON Lines and YAML output and matches mlr 6.24.0.
- [x] A unit test pins that `flatten` as the last verb, and only as the last, stops the unflattening.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

The sink now takes whether the last verb is `flatten`, as mlr 6.24.0 decides by that verb's name (measured with any flags, JSON, JSON Lines, YAML and `-I`). One `MillerPrepipeTests` timing test failed under load and passed on a rerun alone.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 11f09a56 f75a01be 45a3a303.
- 2026-12-26: Doing -> Done. snip data keeps flattened fields in JSON, JSON Lines and YAML when flatten is the last verb
