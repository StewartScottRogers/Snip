---
id: BL-024
title: Intake bat: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-024 — Intake bat: confirm its licence and plan its part tasks

## Goal

bat's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Bat/.

## Context

ADR-0003, ADR-0004. Pinned at v0.27.0 in UpstreamVersions.json; GitHub's licence detection: Apache-2.0 (bat is believed dual MIT/Apache-2.0). Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Bat.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md` names the licence found at v0.27.0, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Bat.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Bat/, plus one task wiring Snip.Bat.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7512fe37 810a0ea7 e4899658.
