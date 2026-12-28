---
id: BL-1008
title: Make Find_TooMuchToGoThrough_GivesUp give up on the Linux CI runner too
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-28
completed:
---
# BL-1008 — Make Find_TooMuchToGoThrough_GivesUp give up on the Linux CI runner too

## Goal

`Find_TooMuchToGoThrough_GivesUp` passes on the Linux CI runner, and `\X` still gives up on hostile work.

## Context

CI run 52301608124 (commit 5a5b3551), job 161749626641: `\Xz` over `marks` returned nothing instead of the matching error, after 22 s. The test is from BL-1001.

## Acceptance criteria

- [ ] `Find_TooMuchToGoThrough_GivesUp` passes in the Linux "Build and test" job, well inside its time budget, with nothing it checks weakened.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: c85baee4.
