---
id: BL-005
title: Build Snip.Output: the --output text|json contract and path display
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Output.UnitLibrary, Snip.Output.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-005 — Build Snip.Output: the --output text|json contract and path display

## Goal

Snip.Output gives every port one way to write text or JSON results, colours, and paths.

## Context

System.Text.Json with source generation (AOT). Upstream-exact output stays the default (ADR-0002); JSON is an extension where the upstream has none.

## Acceptance criteria

- [ ] Writers for text and JSON lines, colour on/off decision from options and environment (NO_COLOR, terminal detection injected).
- [ ] Path display matches fd's rules for relative paths and separators on Windows and Unix.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 37816ed1 9301e998 c73dfc7b.
- 2026-12-16: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-16: Backlog -> Doing. Criteria at claim: 37816ed1 9301e998 c73dfc7b.
