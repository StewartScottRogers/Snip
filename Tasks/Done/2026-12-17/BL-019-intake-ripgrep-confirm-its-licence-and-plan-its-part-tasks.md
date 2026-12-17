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
completed: 2026-12-17
---
# BL-019 — Intake ripgrep: confirm its licence and plan its part tasks

## Goal

ripgrep's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Ripgrep/.

## Context

ADR-0003, ADR-0004. Pinned at 16.0.0 in UpstreamVersions.json; GitHub's licence detection: Unlicense (ripgrep is believed dual Unlicense/MIT). Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Ripgrep.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md` names the licence found at 16.0.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Ripgrep.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Ripgrep/, plus one task wiring Snip.Ripgrep.UnitLibrary.

## Notes

- Licence confirmed at tag 16.0.0 from COPYING, UNLICENSE, LICENSE-MIT and Cargo.toml (`Unlicense OR MIT`), fetched read-only with gh api before any source was read. Snip takes it under MIT (as for fd), so the port may read and translate source; attribution in Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md.
- Inventory measured with the pinned rg 16.0.0 from Get-UpstreamBinaries.ps1's cache on a small git fixture; options from rg's own --help. Default taken: one-file output quoted because rg's parallel file order is not stable. Found a parser quirk worth pinning: `--x` acts as `-x` (filed into BL-058).
- Part tasks filed: BL-058, BL-059 (Options, disjoint Flags and FileTypes subfolders), BL-060 (Matcher), BL-061, BL-062 (Searcher), BL-063, BL-064, BL-065 (Printer), BL-066 (wiring, also waits on the shared re-measures BL-035, BL-036, BL-041) and BL-067 (differential tests; the harness already finds rg through SNIP_UPSTREAM_RIPGREP). BL-057 moves fd's Rust regex translator to Shared/ first (ADR-0004), since ripgrep uses the same regex crate syntax.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f9bd2930 c973f861 60f246e0.
- 2026-12-17: Doing -> Done. ripgrep's licence (Unlicense OR MIT, taken under MIT) and attribution recorded, its options, exit codes and environment measured on rg 16.0.0, and its part tasks BL-057 to BL-067 filed
