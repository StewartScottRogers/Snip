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
completed: 2026-12-17
---
# BL-022 — Intake gdu: confirm its licence and plan its part tasks

## Goal

gdu's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Gdu/.

## Context

ADR-0003, ADR-0004. Pinned at v6.0.0 in UpstreamVersions.json; GitHub's licence detection: MIT. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Gdu.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md` names the licence found at v6.0.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Gdu.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Gdu/, plus one task wiring Snip.Gdu.UnitLibrary.

## Notes

- Licence confirmed from LICENSE.md at tag v6.0.0 (fetched with gh api): MIT, Copyright 2020-2021 Daniel Milde; no NOTICE file. Source may be read and translated.
- Measured with the pinned gdu.exe 6.0.0 (Windows x64) in non-interactive mode, which gdu enters by itself when stdout is a pipe. Exit codes: 0 success, 1 every error (one stderr line "Error: ..."). Config file: USERPROFILE\.gdu.yaml on Windows (measured), --config-file overrides; no GDU_* option variables.
- Decision (default taken): the first port scope is non-interactive mode; the terminal UI, web UI, database, archive browsing and --show-disks are follow-ups the wiring task BL-088 files. No ADR: this follows ADR-0002/0005 and changes no upstream behaviour.
- gdu has no options part library, so BL-082 creates Snip.Gdu.Options (as fzf's Snip.Fzf.Options), keeping the hub wiring only.
- Filed: BL-082 Options (new project), BL-083 Scanner, BL-084 Scanner filters (after BL-083), BL-085 Analysis (after BL-083), BL-086 Report text (after BL-083, BL-085), BL-087 Report JSON (after BL-086), BL-088 wiring Snip.Gdu.UnitLibrary (after all), BL-089 differential tests (after BL-088).
- Only Markdown changed (no .cs or project file), so the docs pipeline's verify step does not apply.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 74f7a9c3 7a49c4a7 03e1baf9.
- 2026-12-17: Doing -> Done. gdu licence (MIT) and attribution recorded, behaviour inventoried from gdu 6.0.0, part tasks BL-082..BL-089 filed
