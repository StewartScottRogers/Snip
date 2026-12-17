---
id: BL-186
title: Port Miller's auto-flatten and auto-unflatten into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180, BL-183]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten]
requirement: none
created: 2026-12-17
completed:
---
# BL-186 — Port Miller's auto-flatten and auto-unflatten into Snip.Miller.Formats

## Goal

Snip.Miller.Formats flattens nested maps and arrays for non-JSON output and unflattens them for JSON output with --flatsep, as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams and BL-183's JSON values. Cover --flatsep / --oflatsep, empty map and empty array flattening ({} and []), --no-auto-flatten and --no-auto-unflatten, and the rule that unflatten applies only when output is JSON and input is not.

## Acceptance criteria

- [ ] Auto-flatten and auto-unflatten each have unit tests with mlr 6.24.0's measured output, including --flatsep and empty maps and arrays.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 327bf5be 960668a0.
