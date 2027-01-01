---
id: BL-1028
title: Record diffutils' licence and pin GNU diff as snip diff's oracle
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Documentation/Planning/Decisions, UpstreamVersions.json, Get-UpstreamBinaries.ps1, Set-DifferentialEnvironment.ps1, Set-DifferentialEnvironment.sh, CLAUDE.md, DarkFactory/LaneRules.md]
requirement: none
created: 2026-12-30
completed: 2026-12-30
---
# BL-1028 — Record diffutils' licence and pin GNU diff as snip diff's oracle

## Goal

GNU diffutils' licence is confirmed and recorded, and one release of GNU `diff` is pinned as `snip diff`'s oracle.

## Context

Stewart approved `snip diff` on 2026-12-30, asked in Snip's session after Snippy's request of the same day. It is the one
new command. ADR-0003: the licence is recorded before anything else, and diffutils (GPL-3.0) source is never read: work
from its documentation and observed behaviour only. Snippy researched 3.12; pin what is current.

## Acceptance criteria

- [x] An ADR records Stewart's approval of `snip diff`, diffutils' licence and that its source is never read.
- [x] `UpstreamVersions.json` pins the release, and a script or a documented way gets that `diff` on Windows and Linux for the differential tests, or the ADR says why they end Inconclusive there.
- [x] The ADR records what was measured about which hunks GNU diff chooses when a change can be shown in more than one way.
- [x] No new package, and the build and fast tests pass.

## Notes

- ADR-0590. The pin is under `oracles` in `UpstreamVersions.json`, not `upstreams`, which the audit and gap offices iterate.
- `touches` widened: `Set-DifferentialEnvironment.sh` (the `.ps1`'s twin) and `DarkFactory/LaneRules.md` (lanes need the rule that
  diffutils' source is never opened). No other task was in Doing.
- For BL-1029: differential tests read `SNIP_UPSTREAM_DIFFUTILS`; the ADR's table gives the hunk cases to pin, and the default
  script stops being the smallest somewhere between 4000 and 8000 random lines.

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: 33149144 5aebcc64 f9bf226b 632fda05.
- 2026-12-30: Doing -> Done. Licence recorded and GNU diff 3.12 pinned (ADR-0590).
