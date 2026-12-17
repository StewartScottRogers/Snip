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
completed: 2026-12-16
---
# BL-033 — Add README.md to Tasks/Done and Tasks/Deferred so the folders exist in every checkout

## Goal

A task can move to Done or Deferred in a fresh checkout.

## Context

Git keeps no empty folder, so `task-board.ps1 move` fails with DirectoryNotFoundException when the state folder is missing, after it has already written the Log line and, for Done, the completed date. Found on BL-011, where Tasks/Done was missing; a lane that splits a task needs Tasks/Deferred. Model the files on Tasks/Doing/README.md. The script itself is a guard file: do not change it here.

## Acceptance criteria

- [x] `git ls-files Tasks/Done/README.md Tasks/Deferred/README.md` lists both files.
- [x] Each README says what its state means, as the table in `.claude/skills/task-board/SKILL.md` does.

## Notes

- Each README takes its meaning from the States table in the task-board skill, worded like the Doing and Blocked READMEs.
- Verified: `git ls-files` lists both files; `dotnet build -warnaserror` is clean and the fast tests pass.
- `dotnet format --verify-no-changes` fails on the import order in `CommandCatalogue.cs`, which this task does not touch; BL-029 and BL-032 (in Doing on other lanes) cover it, so it is left to them.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 4fb5cd05 59134257.
- 2026-12-16: Doing -> Done. Tasks/Done and Tasks/Deferred exist in every checkout, each with a README saying what its state means.
