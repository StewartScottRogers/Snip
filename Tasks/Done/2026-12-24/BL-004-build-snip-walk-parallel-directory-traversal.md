---
id: BL-004
title: Build Snip.Walk: parallel directory traversal
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-003]
touches: [Snip.Walk.UnitLibrary, Snip.Walk.UnitTests, Snip.Walk.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed: 2026-12-24
---
# BL-004 — Build Snip.Walk: parallel directory traversal

## Goal

Snip.Walk walks a directory tree in parallel, honouring Snip.Ignore, depth limits and symbolic-link rules.

## Context

Shared layer (ADR-0004) used by fd, ripgrep, eza, gdu and duff. System.IO enumeration; deterministic ordering option for tests and differential runs.

## Acceptance criteria

- [x] The work was done elsewhere: BL-039 and BL-040, all in `Done`.

## Notes

Closed by BL-928 as already done elsewhere: BL-039 and BL-040.

The criteria before that, none of them ticked:

- Depth limits, follow/no-follow symlinks, one-file-system, and ignore rules are options of one walker.
- Unit tests run over an injected file-system seam; a `Snip.Walk.IntegrationTests` project covers a real temporary tree.
- Measure-CodeQuality.ps1 passes.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: cc1ec5c4 c4908656 c73dfc7b.
- 2026-12-16: Doing -> Deferred. Split for cost into BL-039 and BL-040.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 56cdd76f.
- 2026-12-24: Doing -> Done. No open work: done by BL-039 and BL-040 (ADR-0395, BL-928).
