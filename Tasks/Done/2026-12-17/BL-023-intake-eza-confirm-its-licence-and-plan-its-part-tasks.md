---
id: BL-023
title: Intake eza: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Eza.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-023 — Intake eza: confirm its licence and plan its part tasks

## Goal

eza's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Eza/.

## Context

ADR-0003, ADR-0004. Pinned at v0.23.5 in UpstreamVersions.json; GitHub's licence detection: EUPL-1.2: independent reimplementation only (ADR-0003). Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Eza.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md` names the licence found at v0.23.5, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Eza.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Eza/, plus one task wiring Snip.Eza.UnitLibrary.

## Notes

- Licence confirmed at tag v0.23.5 from LICENSE.txt (EUPL-1.2), Cargo.toml (license = "EUPL-1.2"), REUSE.toml and the SPDX headers; LICENSES/ also holds MIT (code kept from exa) and CC-BY-4.0 (docs). No NOTICE. No source file was read: only licence files, README.md and man/eza.1.md.
- Measured with the pinned eza.exe 0.23.5 (Windows x64) from Git Bash with MSYS_NO_PATHCONV=1. Finding: with no FILE and a non-terminal stdin, eza reads file names from stdin even without --stdin, so an empty redirected stdin lists nothing; differential cases must name their paths. Exit codes measured: 0, 2 (parser errors and a missing FILE, where the man page says 3 and 1), 3 (EZA_STRICT).
- Decision (default taken, no ADR: it follows ADR-0003 and the root rules): no Eza library may read eza's or exa's source; the attribution is the upstream's name and link only, since no eza code ships.
- Decision (default taken): Original/Eza/ has no options library, so BL-091 creates Snip.Eza.Options rather than putting the parser in the wiring project, keeping it parallel with the other parts. --code/--loc are left to follow-ups the wiring task files.
- Filed: BL-091 Options (new project), BL-092 Metadata, BL-093 Git, BL-094 Sorting (after BL-092), BL-095 Tree (after BL-092, BL-094), BL-096 Render (after BL-092), BL-097 wiring Snip.Eza.UnitLibrary (after all six), BL-098 differential tests (after BL-097). The harness and Set-DifferentialEnvironment.ps1 already know eza.
- Only Markdown changed; dotnet build and the fast tests were run before the move to Done.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0eebd372 250b2baa 24b79aba.
- 2026-12-17: Doing -> Done. eza licence (EUPL-1.2, no source reading) and attribution recorded, behaviour inventoried from eza 0.23.5, part tasks BL-091..BL-098 filed
