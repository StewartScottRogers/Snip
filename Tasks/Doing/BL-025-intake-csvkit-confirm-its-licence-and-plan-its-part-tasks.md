---
id: BL-025
title: Intake csvkit: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-025 — Intake csvkit: confirm its licence and plan its part tasks

## Goal

csvkit's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Csvkit/.

## Context

ADR-0003, ADR-0004. Pinned at 2.2.0 in UpstreamVersions.json; GitHub's licence detection: MIT. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Csvkit.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md` names the licence found at 2.2.0, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Csvkit.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Csvkit/, plus one task wiring Snip.Csvkit.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 3d604c4d 6cf15ae8 97481aef.
