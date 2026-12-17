---
id: BL-033
title: Add README.md to Tasks/Done and Tasks/Deferred so the folders exist in every checkout
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Tasks/Done/README.md, Tasks/Deferred/README.md]
requirement: none
created: 2026-12-16
completed:
---
# BL-033 — Add README.md to Tasks/Done and Tasks/Deferred so the folders exist in every checkout

## Goal

A task can move to Done or Deferred in a fresh checkout.

## Context

Git keeps no empty folder, so `task-board.ps1 move` fails with DirectoryNotFoundException when the state folder is missing, after it has already written the Log line and, for Done, the completed date. Found on BL-011, where Tasks/Done was missing; a lane that splits a task needs Tasks/Deferred. Model the files on Tasks/Doing/README.md. The script itself is a guard file: do not change it here.

## Acceptance criteria

- [ ] `git ls-files Tasks/Done/README.md Tasks/Deferred/README.md` lists both files.
- [ ] Each README says what its state means, as the table in `.claude/skills/task-board/SKILL.md` does.

## Notes

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 4fb5cd05 59134257.
