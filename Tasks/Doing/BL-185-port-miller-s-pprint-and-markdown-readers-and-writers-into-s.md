---
id: BL-185
title: Port Miller's PPRINT and Markdown readers and writers into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Pprint, Original/Miller/Snip.Miller.Formats.UnitLibrary/Markdown, Original/Miller/Snip.Miller.Formats.UnitTests/Pprint, Original/Miller/Snip.Miller.Formats.UnitTests/Markdown]
requirement: none
created: 2026-12-17
completed:
---
# BL-185 — Port Miller's PPRINT and Markdown readers and writers into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes PPRINT (plain and barred) and Markdown byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Cover column padding, empty values shown as -, schema change blocks, --barred output and barred input, --right, and Markdown's escaping of |.

## Acceptance criteria

- [ ] PPRINT (plain and barred) and Markdown each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [ ] --barred and --right each have a unit test with mlr 6.24.0's measured output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9859282d 251d456c 960668a0.
