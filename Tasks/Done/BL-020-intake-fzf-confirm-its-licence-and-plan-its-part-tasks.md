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
completed: 2026-12-17
---
# BL-020 — Intake fzf: confirm its licence and plan its part tasks

## Goal

fzf's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Fzf/.

## Context

ADR-0003, ADR-0004. Pinned at v0.76.0 in UpstreamVersions.json; GitHub's licence detection: MIT. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Fzf.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md` names the licence found at v0.76.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Fzf.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Fzf/, plus one task wiring Snip.Fzf.UnitLibrary.

## Notes

- Licence confirmed from LICENSE at tag v0.76.0 (fetched from raw.githubusercontent.com): MIT, Copyright (c) 2013-2026 Junegunn Choi; no NOTICE file. Source may be read and translated.
- Measured with the pinned fzf.exe 0.76.0 (Windows x64) in filter mode only: without -f, fzf waits for a terminal (a run with no TTY did not exit). Exit codes 0/1/2 measured; 126/127/130 from the man page (fzf --man). Run from Git Bash with MSYS_NO_PATHCONV=1, otherwise -d / is rewritten to a Windows path.
- Decision (default taken): the first port scope is headless --filter mode; the interactive finder is follow-up work the wiring task BL-079 files. No ADR: this follows ADR-0002/0005 and changes no upstream behaviour.
- Filed: BL-075 Algorithm, BL-076 Options, BL-077 Query (after BL-075), BL-078 Filter (after BL-075, BL-077), BL-079 wiring Snip.Fzf.UnitLibrary (after all four), BL-080 differential tests (after BL-079). The harness already passes stdin, checked in ProcessCommand/ChildProcessRunner.
- SnipInvocation has no environment seam; BL-076 takes FZF_DEFAULT_OPTS lookup as an injected function inside Snip.Fzf.Options rather than changing Snip.Command.Abstractions.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 77933fa4 acfbacd6 31158af6.
- 2026-12-17: Doing -> Done. fzf licence (MIT) and attribution recorded, behaviour inventoried from fzf 0.76.0, part tasks BL-075..BL-080 filed
