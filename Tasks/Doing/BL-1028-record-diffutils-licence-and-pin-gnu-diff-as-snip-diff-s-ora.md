---
id: BL-1028
title: Record diffutils' licence and pin GNU diff as snip diff's oracle
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Documentation/Planning/Decisions, UpstreamVersions.json, Get-UpstreamBinaries.ps1, Set-DifferentialEnvironment.ps1, CLAUDE.md]
requirement: none
created: 2026-12-30
completed:
---
# BL-1028 — Record diffutils' licence and pin GNU diff as snip diff's oracle

## Goal

GNU diffutils' licence is confirmed and recorded, and one release of GNU `diff` is pinned as `snip diff`'s oracle.

## Context

Stewart approved `snip diff` on 2026-12-30, asked in Snip's session after Snippy's request of the same day. It is the one
new command. ADR-0003: the licence is recorded before anything else, and diffutils (GPL-3.0) source is never read: work
from its documentation and observed behaviour only. Snippy researched 3.12; pin what is current.

## Acceptance criteria

- [ ] An ADR records Stewart's approval of `snip diff`, diffutils' licence and that its source is never read.
- [ ] `UpstreamVersions.json` pins the release, and a script or a documented way gets that `diff` on Windows and Linux for the differential tests, or the ADR says why they end Inconclusive there.
- [ ] The ADR records what was measured about which hunks GNU diff chooses when a change can be shown in more than one way.
- [ ] No new package, and the build and fast tests pass.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: 33149144 5aebcc64 f9bf226b 632fda05.
