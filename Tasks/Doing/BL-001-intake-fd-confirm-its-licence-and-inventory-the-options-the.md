---
id: BL-001
title: Intake fd: confirm its licence and inventory the options the slice needs
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fd.md]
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

- [ ] `Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md` names fd's licence(s) as found at tag v10.5.2 and the attribution Snip ships.
- [ ] `Documentation/Product/Upstreams/Fd.md` lists the slice's options (at least: pattern, `-e`, `-t`, `-H`, `-I`, `-d`, `-a`, `-0`, `-g`, `-x`), each with its fd 10.5.2 behaviour and exit codes, measured from the real binary.
- [ ] The same file says whether the port reads fd's source or reimplements from behaviour, per ADR-0003.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 41aa566e f8f9edf3 b67ceed6.
- 2026-12-16: Doing -> Blocked. Stewart: will you put fd 10.5.2 on PATH, or allow lanes to download pinned releases (gh release is denied to them)? The slice's options cannot be measured without the binary. (Lane 1 could not integrate its code: fast tests failed twice (no test named: Z:\repos\Snip.lanes\lane-1\Snip.slnx : error MSB4025:    at Microsoft.Build.Construction.SolutionFile.ParseUsingNewPa...; then no test named: Z:\repos\Snip.lanes\lane-1\Snip.slnx : error MSB4025:    at Microsoft.Build.Construction.SolutionFile.ParseUsingNewPa...) after rebasing onto the other lanes' work. The code is on branch factory/BL-001-lane-1-20261216-193010; start with git cherry-pick --no-commit factory/BL-001-lane-1-20261216-193010 and fix it.)
- 2026-12-16: Blocked -> Backlog. Stewart chose to let lanes download the pinned releases (ADR-0015): fd 10.5.2 is in the cache Get-UpstreamBinaries.ps1 fills, and the fast-test filter bug that parked it is fixed (1a962c8). Start from git cherry-pick --no-commit factory/BL-001-lane-1-20261216-193010.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 41aa566e f8f9edf3 b67ceed6.
