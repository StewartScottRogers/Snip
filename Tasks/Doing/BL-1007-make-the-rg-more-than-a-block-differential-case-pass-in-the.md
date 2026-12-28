---
id: BL-1007
title: Make the rg more-than-a-block differential case pass in the macOS integration job
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep, Conformance/Ripgrep]
requirement: none
created: 2026-12-28
completed:
---
# BL-1007 — Make the rg more-than-a-block differential case pass in the macOS integration job

## Goal

The `more than a block` comparison of `snip search` with `rg` passes on the macOS integration runner.

## Context

Job 161632463256 of run 52266413930 (a `macos-15` runner) is green but the row `more than a block` of `Snip.Conformance.Ripgrep.IntegrationTests` fails. Read its log.

## Acceptance criteria

- [ ] The `more than a block` row passes in the macOS Integration job, or a measured difference of rg itself is recorded and the row compares what rg fixes.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 33727bab.
