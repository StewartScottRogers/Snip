---
id: BL-180
title: Lay Snip.Miller.Formats' reader and writer seams, separators and comments, with DKVP and NIDX
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Snip.Miller.Formats.UnitLibrary.csproj, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvp, Original/Miller/Snip.Miller.Formats.UnitLibrary/Nidx, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Dkvp, Original/Miller/Snip.Miller.Formats.UnitTests/Nidx]
requirement: none
created: 2026-12-17
completed:
---
# BL-180 — Lay Snip.Miller.Formats' reader and writer seams, separators and comments, with DKVP and NIDX

## Goal

Snip.Miller.Formats has its record reader and writer seams, its separator and comment options, and reads and writes DKVP and NIDX byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Add the Snip.Miller.Records project reference; in Abstractions/ put the reader and writer interfaces the other formats implement, the reader and writer options (--ifs/--ofs/--ips/--ops/--irs/--ors, --repifs, --ifs-regex, --ips-regex, named separators such as comma, tab, space, semicolon, pipe, and each format's default separators) and comment handling (--pass-comments, --skip-comments, --pass-comments-with, --skip-comments-with), shared by every format.

## Acceptance criteria

- [ ] DKVP and NIDX each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [ ] The separator flags (including --repifs, --ifs-regex and the named separators) and the comment flags each have a unit test with mlr 6.24.0's measured output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 76d3b129 c1293b3e 960668a0.
