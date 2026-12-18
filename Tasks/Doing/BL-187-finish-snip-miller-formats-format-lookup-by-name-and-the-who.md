---
id: BL-187
title: Finish Snip.Miller.Formats: format lookup by name and the whole-library quality gate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180, BL-181, BL-182, BL-183, BL-184, BL-185, BL-186]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue]
requirement: none
created: 2026-12-17
completed:
---
# BL-187 — Finish Snip.Miller.Formats: format lookup by name and the whole-library quality gate

## Goal

Snip.Miller.Formats picks a reader and writer by Miller's format names and flags (--icsv, --ojson, --c2p, --io and the rest) and the whole library passes every quality gate.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. The last part of BL-168. Map every format name and shorthand flag mlr 6.24.0 accepts for the formats ported in BL-180 to BL-186 onto the readers and writers, and check BL-168's criteria across the whole library: each format in BL-168's Goal reads and writes byte for byte, every flag in BL-168's Context has a measured unit test, and malformed input gives Miller's messages.

## Acceptance criteria

- [ ] Each format in BL-168's Goal (CSV, CSV-lite, TSV, JSON, JSON Lines, DKVP, NIDX, XTAB, PPRINT plain and barred, Markdown) is reached by its mlr 6.24.0 format names and shorthand flags, each pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4132a1d5 960668a0.
