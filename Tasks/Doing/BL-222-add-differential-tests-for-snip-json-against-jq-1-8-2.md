---
id: BL-222
title: Add differential tests for snip json against jq-1.8.2
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-221]
touches: [Conformance/Jq/Snip.Conformance.Jq.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
# BL-222 — Add differential tests for snip json against jq-1.8.2

## Goal

Differential tests run snip json and the pinned jq-1.8.2 binary on the same fixtures and compare exit code, stdout and stderr byte for byte.

## Context

Filed by BL-026. Use Conformance/Harness (the pinned binary from Get-UpstreamBinaries.ps1). Cover every row of Jq.md's measurement table. Check first that the harness runs one jq case; file any harness work as its own task. Platform: Windows writes CR LF; pin or record differences in KnownDifferences.txt. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] A differential test per row of Jq.md's measured table passes against jq-1.8.2.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 224e1c49 afa6a2f6.
