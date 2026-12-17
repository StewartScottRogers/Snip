---
id: BL-007
title: Port fd's entry filters into Snip.Fd.Filters
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Filters.UnitLibrary, Snip.Fd.Filters.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-007 — Port fd's entry filters into Snip.Fd.Filters

## Goal

Snip.Fd.Filters decides whether a walked entry matches fd's pattern, extension, type, size and time filters.

## Context

Behaviour: Documentation/Product/Upstreams/Fd.md (BL-001). Regex over System.Text.RegularExpressions; smart case as fd.

## Acceptance criteria

- [ ] Regex and `-g` glob patterns, smart case, `-e`, `-t f/d/l/x/e`, `-S`, `--changed-within/before` each have unit tests.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: e971443a c73dfc7b.
