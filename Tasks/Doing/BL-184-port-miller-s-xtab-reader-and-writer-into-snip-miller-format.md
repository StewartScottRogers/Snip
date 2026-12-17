---
id: BL-184
title: Port Miller's XTAB reader and writer into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Xtab, Original/Miller/Snip.Miller.Formats.UnitTests/Xtab]
requirement: none
created: 2026-12-17
completed:
---
# BL-184 — Port Miller's XTAB reader and writer into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes XTAB byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Cover XTAB's key padding, blank-line record separation, --ips/--ops for XTAB and --right alignment if 6.24.0 applies it to XTAB.

## Acceptance criteria

- [ ] XTAB reads and writes the fixtures of its unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [ ] XTAB's separator flags each have a unit test with mlr 6.24.0's measured output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: bad251fc 758a1e3b 960668a0.
