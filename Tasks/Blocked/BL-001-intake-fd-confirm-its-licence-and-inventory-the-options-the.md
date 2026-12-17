---
id: BL-001
title: Intake fd: confirm its licence and inventory the options the slice needs
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fd.md, Documentation/README.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-001 — Intake fd: confirm its licence and inventory the options the slice needs

## Goal

fd's licence, attribution and the option subset of the first slice are recorded, so the fd part tasks can start.

## Context

ADR-0003 (licences first), ADR-0005 (vertical slice). fd is pinned at v10.5.2 in UpstreamVersions.json; GitHub detects Apache-2.0 only, and fd is believed to be dual MIT/Apache-2.0: confirm from the repository's LICENSE files at that tag.

## Acceptance criteria

- [x] `Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md` names fd's licence(s) as found at tag v10.5.2 and the attribution Snip ships.
- [ ] `Documentation/Product/Upstreams/Fd.md` lists the slice's options (at least: pattern, `-e`, `-t`, `-H`, `-I`, `-d`, `-a`, `-0`, `-g`, `-x`), each with its fd 10.5.2 behaviour and exit codes, measured from the real binary.
- [x] The same file says whether the port reads fd's source or reimplements from behaviour, per ADR-0003.

## Notes

- Licence read with `gh api` at tag v10.5.2 (licence files, Cargo.toml and README.md only; no source): `MIT OR Apache-2.0`, no NOTICE file. Snip takes fd under MIT, so the port may read and translate its source.
- `Documentation/README.md` added to `touches`: its `Product/` row now names `Upstreams/`. No other task was in Doing.
- Not done: criterion 2, the measured options. Set-DifferentialEnvironment.ps1 reports fd missing, and the factory denies lanes `gh release` (`$Forbidden` in DarkFactory/Prompts.ps1: commands only Stewart may authorize). A compound command including `gh release view` and `gh release download`, then `gh release view` alone, were both denied. The release was not fetched another way (curl, `gh api`), since that would only go round the denial. The table in Fd.md says "not measured".
- To clear: Stewart puts fd 10.5.2 on PATH (the release page is https://github.com/sharkdp/fd/releases/tag/v10.5.2), or says lanes may download pinned releases and how. The next run then only measures the options and fills that table. Set-DifferentialEnvironment.ps1 found none of the other nine upstreams at its pinned version either, so BL-012 and later measuring will meet the same blocker.
- Filed BL-028: nothing Snip ships carries a third-party notice yet.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 41aa566e f8f9edf3 b67ceed6.
- 2026-12-16: Doing -> Blocked. Stewart: will you put fd 10.5.2 on PATH, or allow lanes to download pinned releases (gh release is denied to them)? The slice's options cannot be measured without the binary.
