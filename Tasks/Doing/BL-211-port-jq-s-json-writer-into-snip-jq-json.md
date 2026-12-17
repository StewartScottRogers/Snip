---
id: BL-211
title: Port jq's JSON writer into Snip.Jq.Json
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-210]
touches: [Original/Jq/Snip.Jq.Json.UnitLibrary/Writing, Original/Jq/Snip.Jq.Json.UnitTests/Writing]
requirement: none
created: 2026-12-17
completed:
---
# BL-211 — Port jq's JSON writer into Snip.Jq.Json

## Goal

Snip.Jq.Json writes values as jq-1.8.2 does: pretty (indent 0-7, -1, --tab), -c, -a, -S, -r, -j, --raw-output0, --seq record separators and -C colour with JQ_COLORS.

## Context

Filed by BL-026. Numbers: a literal keeps its canonical text; a computed double prints with 17 significant digits as measured (1e+20, 1.7976931348623157e+308). Colours: default SGR codes measured in Jq.md (null 0;90, keys 1;34, punctuation 1;39); an invalid JQ_COLORS writes `Failed to set $JQ_COLORS` and keeps the defaults. Code in Writing, tests in Writing. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Every output option above has a unit test pinning jq-1.8.2's measured bytes.
- [ ] JQ_COLORS parsing, valid and invalid, is pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 4c903259 941dd15f d32b0894.
