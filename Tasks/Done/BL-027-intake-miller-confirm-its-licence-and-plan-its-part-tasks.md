---
id: BL-027
title: Intake Miller: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-027 — Intake Miller: confirm its licence and plan its part tasks

## Goal

Miller's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Miller/.

## Context

ADR-0003, ADR-0004. Pinned at v6.24.0 in UpstreamVersions.json; GitHub's licence detection: not asserted by GitHub. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Miller.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md` names the licence found at v6.24.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Miller.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Miller/, plus one task wiring Snip.Miller.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9a184ffb e22f2dc0 3feeedc4.
- 2026-12-17: Doing -> Done. Miller licence (BSD-2-Clause) and attribution recorded, behaviour inventoried from mlr 6.24.0, part tasks BL-166..BL-177 filed
