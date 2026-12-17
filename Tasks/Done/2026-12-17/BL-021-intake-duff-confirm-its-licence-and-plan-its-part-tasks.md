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
completed: 2026-12-17
---
# BL-021 — Intake duff: confirm its licence and plan its part tasks

## Goal

duff's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Duff/.

## Context

ADR-0003, ADR-0004. Pinned at 0.5.2 in UpstreamVersions.json; GitHub's licence detection: not asserted by GitHub. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Duff.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md` names the licence found at 0.5.2, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Duff.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Duff/, plus one task wiring Snip.Duff.UnitLibrary.

## Notes

- Licence: zlib/libpng, confirmed from COPYING, README and src/duff.c at tag 0.5.2 (source tarball from GitHub, read after the licence). The bundled sha-asaddi files are BSD-2-Clause; Snip uses the BCL digests instead.
- duff publishes no release binary and no C compiler is available to a lane, so the inventory in Documentation/Product/Upstreams/Duff.md is read from the 0.5.2 source (getopt string, printf and error() text, exit calls), not measured from a binary. Decision recorded in ADR-0032.
- Part tasks: BL-069 (Snip.Duff.Grouping), BL-070 (Snip.Duff.Verification), BL-071 (wiring Snip.Duff.UnitLibrary), plus BL-072 (differential tests, Conformance/Duff), each in its own projects.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 39843c95 7fd1ec54 0e2c1060.
- 2026-12-17: Doing -> Done. duff 0.5.2's zlib licence, inventory and part tasks BL-069..BL-072 are recorded
