---
id: BL-022
title: Intake gdu: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-022 — Intake gdu: confirm its licence and plan its part tasks

## Goal

gdu's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Gdu/.

## Context

ADR-0003, ADR-0004. Pinned at v6.0.0 in UpstreamVersions.json; GitHub's licence detection: MIT. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Gdu.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md` names the licence found at v6.0.0, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Gdu.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Gdu/, plus one task wiring Snip.Gdu.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 74f7a9c3 7a49c4a7 03e1baf9.
