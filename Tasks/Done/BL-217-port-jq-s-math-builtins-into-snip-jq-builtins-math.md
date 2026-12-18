---
id: BL-217
title: Port jq's math builtins into Snip.Jq.Builtins.Math
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241, BL-242]
touches: [Original/Jq/Snip.Jq.Builtins.Math.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Math.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-217 — Port jq's math builtins into Snip.Jq.Builtins.Math

## Goal

Snip.Jq.Builtins.Math provides jq-1.8.2's numeric builtins: the libm one-, two- and three-argument functions (floor, sqrt, pow, log, fma, ...), infinite, nan, isinfinite, isnan, isnormal, significand, frexp, ldexp, abs, toarray, tonumber, have_decnum, have_literal_numbers, and the arithmetic operators' number rules.

## Context

Filed by BL-026. Measure `builtins` output on jq-1.8.2 for the exact list of math functions it has. Arithmetic turns literals into doubles (`.+0` on 100000000000000000001 gives 1e+20). One file per builtin. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Every math builtin jq-1.8.2 lists has a unit test pinning its measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Math.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: BL-240 (Done) already ported `tojson`, `fromjson`, `tostring`, `implode`, `explode`, `tonumber`, `infinite`, `nan`, `isinfinite`, `isnan` and `isnormal` in `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/` (see ADR-0131). Skip any of them this task lists; port the rest.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 81cdab14 e43a7f9f.
- 2026-12-18: Doing -> Done. Every jq-1.8.2 math builtin and abs ported, calling the platform C library as jq does (ADR-0146); 152 tests pin measured output, all gates pass
