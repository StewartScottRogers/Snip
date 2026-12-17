---
id: BL-023
title: Intake eza: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Eza.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-023 — Intake eza: confirm its licence and plan its part tasks

## Goal

eza's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Eza/.

## Context

ADR-0003, ADR-0004. Pinned at v0.23.5 in UpstreamVersions.json; GitHub's licence detection: EUPL-1.2: independent reimplementation only (ADR-0003). Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Eza.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md` names the licence found at v0.23.5, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Eza.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Eza/, plus one task wiring Snip.Eza.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0eebd372 250b2baa 24b79aba.
