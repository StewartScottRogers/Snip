---
id: BL-449
title: Read a JSON nan as jq's positive nan in Snip.Jq.Json
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Json.UnitLibrary/Values/JqNumberLiteral.cs, Original/Jq/Snip.Jq.Json.UnitTests/Values]
requirement: none
created: 2026-12-21
completed:
---
# BL-449 — Read a JSON nan as jq's positive nan in Snip.Jq.Json

## Goal

`snip json` reads `nan` and `-nan` from JSON text, and from `tonumber`, as jq-1.8.2's positive not-a-number.

## Context

Found by BL-309, which gave the `nan` builtin its clear sign bit. `Values/JqNumberLiteral.ParseSpecial` still returns
`double.NaN`, whose sign bit is set. Measured on jq-1.8.2 for Windows and Linux: input `[nan,-nan]` with
`[copysign(3; .[]), (.[]|-.|copysign(3;.))]` gives `[3,3,-3,-3]` where snip gives `[-3,-3,3,3]`, and
`["nan"|tonumber|copysign(-3;.)]` gives `[3]` where snip gives `[-3]`. `Core/JqNanBuiltin` in Snip.Jq.Evaluator shows how the
bits are set explicitly.

## Acceptance criteria

- [ ] Unit tests in Snip.Jq.Json.UnitTests assert that `nan`, `-nan` and `+nan` read as a not-a-number whose sign bit is clear.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 9b4a3184 d32b0894.
