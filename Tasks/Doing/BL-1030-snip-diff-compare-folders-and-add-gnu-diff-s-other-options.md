---
id: BL-1030
title: snip diff: compare folders and add GNU diff's other options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1029]
touches: [Original/Diff, Conformance/Diff]
requirement: none
created: 2026-12-30
completed:
---
# BL-1030 — snip diff: compare folders and add GNU diff's other options

## Goal

`snip diff` compares folders and takes GNU diff's other commonly used options.

## Context

Follows BL-1029. Snippy's request of 2026-12-30 leaves folder comparison and the other options to follow. Split this
with `task-planner` if it is too big for one run.

## Acceptance criteria

- [ ] Differential tests match the pinned `diff` for folder comparison (`-r`) and for each option added.
- [ ] What is not ported ends with exit code 2 and says so.
- [ ] The quality gates and fast tests pass.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: edcc3010 a37f264a 792bd323.
