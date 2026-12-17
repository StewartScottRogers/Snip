---
id: BL-197
title: Port Miller's string DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/String]
requirement: none
created: 2026-12-17
completed:
---
# BL-197 — Port Miller's string DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's string functions, each giving mlr 6.24.0's answer: base64_decode base64_encode capitalize clean_whitespace collapse_whitespace contains format gssub gsub hex_decode hex_encode index latin1_to_utf8 leftpad lstrip regextract regextract_or_else rightpad rstrip ssub strip strlen strmatch strmatchx sub substr substr0 substr1 tolower toupper truncate unformat unformatx utf8_to_latin1 ..

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. UTF-8 aware lengths and substr (substr is 0-up, substr0/substr1), format_values; sub/gsub/regextract/regextract_or_else/matchx with Miller's regex dialect (case-insensitive 'i' suffix), toupper/capitalize/lstrip/clean_whitespace, strrev on graphemes as measured, unformat and unformatx. leafcount and percentile belong to other classes.

## Acceptance criteria

- [ ] Every function this task names is registered and callable through the name table with Miller's arity.
- [ ] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under String.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f c9ab67a3.
