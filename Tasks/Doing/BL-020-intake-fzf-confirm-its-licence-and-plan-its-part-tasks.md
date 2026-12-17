---
id: BL-020
title: Intake fzf: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-020 — Intake fzf: confirm its licence and plan its part tasks

## Goal

fzf's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Fzf/.

## Context

ADR-0003, ADR-0004. Pinned at v0.76.0 in UpstreamVersions.json; GitHub's licence detection: MIT. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Fzf.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md` names the licence found at v0.76.0, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Fzf.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Fzf/, plus one task wiring Snip.Fzf.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 77933fa4 acfbacd6 31158af6.
