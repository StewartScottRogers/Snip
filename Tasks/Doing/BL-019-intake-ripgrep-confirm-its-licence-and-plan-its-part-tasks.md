---
id: BL-019
title: Intake ripgrep: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Ripgrep.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-019 — Intake ripgrep: confirm its licence and plan its part tasks

## Goal

ripgrep's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Ripgrep/.

## Context

ADR-0003, ADR-0004. Pinned at 16.0.0 in UpstreamVersions.json; GitHub's licence detection: Unlicense (ripgrep is believed dual Unlicense/MIT). Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Ripgrep.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md` names the licence found at 16.0.0, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Ripgrep.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Ripgrep/, plus one task wiring Snip.Ripgrep.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f9bd2930 c973f861 60f246e0.
