---
id: BL-026
title: Intake jq: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Jq.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-026 — Intake jq: confirm its licence and plan its part tasks

## Goal

jq's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Jq/.

## Context

ADR-0003, ADR-0004. Pinned at jq-1.8.2 in UpstreamVersions.json; GitHub's licence detection: not asserted by GitHub. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Jq.<Part> projects so they run in parallel.

## Acceptance criteria

- [ ] `Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md` names the licence found at jq-1.8.2, the attribution Snip ships, and whether the port may read source.
- [ ] `Documentation/Product/Upstreams/Jq.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [ ] One Backlog task exists per part library in Original/Jq/, plus one task wiring Snip.Jq.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5c7b13ac 9b551cae 6a40a629.
