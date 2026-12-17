---
id: BL-006
title: Port fd's option parsing into Snip.Fd.Options
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Options.UnitLibrary, Snip.Fd.Options.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-006 — Port fd's option parsing into Snip.Fd.Options

## Goal

Snip.Fd.Options turns an fd command line into a typed options record, with fd's errors and exit codes.

## Context

Option list and behaviour: Documentation/Product/Upstreams/Fd.md (BL-001). ADR-0002: fd's exact options.

## Acceptance criteria

- [ ] Every option listed in Fd.md parses as fd 10.5.2 does, including combined short flags and `--` handling.
- [ ] Invalid options give fd's message and exit code.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 79dfb85e 4d321bc3 c73dfc7b.
