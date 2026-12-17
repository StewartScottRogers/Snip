---
id: BL-189
title: Port Miller's arithmetic DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Arithmetic]
requirement: none
created: 2026-12-17
completed:
---
# BL-189 — Port Miller's arithmetic DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's arithmetic functions, each giving mlr 6.24.0's answer: bitcount madd mexp mmul msub pow % & * ** + - .* .+ .- ./ / // << >> >>> ^ | ~.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Int overflow to float, .+ .- .* ./ dot operators, // and % with Miller's floor semantics, bit operators and msub/madd/mexp/mmul, absent and empty rules (absent + 1 is 1).

## Acceptance criteria

- [ ] Every function this task names is registered and callable through the name table with Miller's arity.
- [ ] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Arithmetic.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f 683e4492.
