---
id: BL-008
title: Port fd's result formatting into Snip.Fd.Output
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001, BL-005]
touches: [Snip.Fd.Output.UnitLibrary, Snip.Fd.Output.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-008 — Port fd's result formatting into Snip.Fd.Output

## Goal

Snip.Fd.Output prints results byte for byte as fd does: paths, `-0`, `-a`, `--format`.

## Context

Behaviour: Documentation/Product/Upstreams/Fd.md (BL-001).

## Acceptance criteria

- [ ] Relative and absolute paths, null separators and `--format` placeholders match fd 10.5.2 on named cases.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
