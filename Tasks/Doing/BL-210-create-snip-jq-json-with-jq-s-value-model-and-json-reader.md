---
id: BL-210
title: Create Snip.Jq.Json with jq's value model and JSON reader
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Json.UnitLibrary/Snip.Jq.Json.UnitLibrary.csproj, Original/Jq/Snip.Jq.Json.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.Json.UnitLibrary/Values, Original/Jq/Snip.Jq.Json.UnitLibrary/Reading, Original/Jq/Snip.Jq.Json.UnitTests/Snip.Jq.Json.UnitTests.csproj, Original/Jq/Snip.Jq.Json.UnitTests/Values, Original/Jq/Snip.Jq.Json.UnitTests/Reading, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
# BL-210 — Create Snip.Jq.Json with jq's value model and JSON reader

## Goal

Snip.Jq.Json (a new part library, ADR-0081) holds jq's value model and reads JSON text as jq-1.8.2 does: concatenated values, -R lines, -s slurp, --seq, --stream and --stream-errors events, and jq's parse error messages.

## Context

Filed by BL-026. Create the project with the new-project skill (registered in Snip.slnx). Values: null, booleans, numbers that keep their literal text until arithmetic (100000000000000000001, 1.000 and 1E+1000 for 1e1000 as measured) with a double value, strings, arrays, insertion-ordered objects. Code in Values and Reading, tests in the same subfolders. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Reading `1 2`, `-R` lines, `-s`, `--seq` and `--stream` input gives the values and events Jq.md measures, pinned by unit tests.
- [ ] Each parse error message measured from jq-1.8.2 (at least `Unfinished JSON term at EOF at line 1, column 3`) is pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b0e3be59 7dc3be8c d32b0894.
