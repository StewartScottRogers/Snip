---
id: BL-021
title: Intake duff: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Duff.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-021 — Intake duff: confirm its licence and plan its part tasks

## Goal

duff's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Duff/.

## Context

ADR-0003, ADR-0004. Pinned at 0.5.2 in UpstreamVersions.json; GitHub's licence detection: not asserted by GitHub. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Duff.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md` names the licence found at 0.5.2, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Duff.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Duff/, plus one task wiring Snip.Duff.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 39843c95 7fd1ec54 0e2c1060.
