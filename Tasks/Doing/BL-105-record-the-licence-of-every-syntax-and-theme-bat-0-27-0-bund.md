---
id: BL-105
title: Record the licence of every syntax and theme bat 0.27.0 bundles
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-17
completed:
---
# BL-105 — Record the licence of every syntax and theme bat 0.27.0 bundles

## Goal

Documentation/Product/Upstreams/Bat.md has one row per syntax definition and theme bat 0.27.0 bundles, naming its licence and whether Snip may embed it with attribution.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). ADR-0044. assets/syntaxes and assets/themes hold 94 Git submodules at v0.27.0 (.gitmodules), plus definitions kept in the repository itself (assets/syntaxes/02_Extra) and patches (assets/patches). For each, read only its licence file at the commit v0.27.0 pins (gh api repos/<owner>/<repo>/contents/LICENSE?ref=<sha>), never its syntax or theme content. Docs only: this is the gate the import tasks wait on.

## Acceptance criteria

- [ ] Bat.md has a Syntaxes table and a Themes table, one row per bundled asset at v0.27.0, with its source repository, pinned commit, licence and an Embed yes/no column.
- [ ] Every asset marked no names the reason (no licence file, or a licence that forbids redistribution).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 687c2031 ddf0d680.
