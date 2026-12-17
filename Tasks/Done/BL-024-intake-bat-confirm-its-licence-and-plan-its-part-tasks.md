---
id: BL-024
title: Intake bat: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-024 — Intake bat: confirm its licence and plan its part tasks

## Goal

bat's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Bat/.

## Context

ADR-0003, ADR-0004. Pinned at v0.27.0 in UpstreamVersions.json; GitHub's licence detection: Apache-2.0 (bat is believed dual MIT/Apache-2.0). Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Bat.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md` names the licence found at v0.27.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Bat.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Bat/, plus one task wiring Snip.Bat.UnitLibrary.

## Notes

- Licence confirmed at tag v0.27.0 (gh api): NOTICE, LICENSE-MIT ("Copyright (c) 2018-2023 bat-developers"), LICENSE-APACHE, Cargo.toml `MIT OR Apache-2.0`. Snip takes it under MIT; bat's own source may be read and translated.
- bat's bundled syntaxes and themes (94 submodules) are third-party works under their own licences. Decision recorded in ADR-0043 (decided by Claude under Stewart's delegation): read or embed each only after its licence is recorded in Bat.md; first port scope is output not to a terminal (pager, terminal title and colour-scheme detection later); syntect's engine and the tmTheme reader built by hand.
- Measured with the pinned bat.exe 0.27.0 (Windows x64), piped. Exit codes: 0 success (an unknown --theme only warns), 1 runtime error ("[bat error]: ...", other files still printed), 2 clap command-line error. Environment variables taken from `bat --diagnostic`. --lessopen is not in this build.
- Measuring `--generate-config-file` and `cache --build` wrote %APPDATA%\bat\config and %LOCALAPPDATA%\bat (both new, timestamped this run); both were removed at once (`cache --clear`, rm) so other lanes' bat runs see no config or custom cache.
- bat has no Options part library, so BL-100 creates Snip.Bat.Options (as Fzf and Gdu did); Paging, Decorations, Syntax and Themes each got tasks on disjoint subfolders so they run in parallel.
- Filed: BL-100 Options (new project), BL-101 Paging ranges/squeeze, BL-102 Paging content (-A, binary, tabs), BL-103 Decorations style, BL-104 Decorations Git changes and --diff (after BL-103), BL-105 asset licence inventory (docs), BL-106 Syntax definition reader, BL-107 Syntax state machine (after BL-106), BL-108 Syntax embedding and selection (after BL-105..107), BL-109 Themes engine, BL-110 Themes embedding and selection (after BL-105, BL-109), BL-111 wiring Snip.Bat.UnitLibrary (after all parts), BL-112 differential tests (after BL-111).
- Only Markdown changed (no .cs or project file), so the docs pipeline's verify step does not apply.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7512fe37 810a0ea7 e4899658.
- 2026-12-17: Doing -> Done. bat licence (MIT or Apache-2.0, taken as MIT) and attribution recorded, behaviour inventoried from bat 0.27.0, ADR-0043, part tasks BL-100..BL-112 filed
