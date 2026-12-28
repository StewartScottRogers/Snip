---
id: BL-1005
title: Make the eza created-time differential rows pass in the Linux integration job
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza, Conformance/Eza]
requirement: none
created: 2026-12-28
completed:
---
# BL-1005 — Make the eza created-time differential rows pass in the Linux integration job

## Goal

The created-time comparisons of `snip list` with `eza` pass on the Linux integration runner.

## Context

Job 161635896072 of run 52267467910 (commit bad0bf6b) is green but 3 rows of `CreatedTimeOnUnix_IsTheBirthTime_MatchesEza` (BL-996) fail. Read its log. The rows passed in a container, so compare the runner with it.

## Acceptance criteria

- [ ] All rows of `CreatedTimeOnUnix_IsTheBirthTime_MatchesEza` pass in the Linux Integration job, with nothing they check weakened.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 25525435.
