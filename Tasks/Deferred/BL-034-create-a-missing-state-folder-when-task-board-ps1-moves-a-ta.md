---
id: BL-034
title: Create a missing state folder when task-board.ps1 moves a task
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [.claude/skills/task-board/task-board.ps1]
lane: no
requirement: none
created: 2026-12-16
completed:
---
# BL-034 — Create a missing state folder when task-board.ps1 moves a task

## Goal

`task-board.ps1 move` succeeds when the folder of the target state does not exist.

## Context

Git does not keep empty folders, so a fresh worktree has no `Tasks/Deferred` until a task is deferred. In BL-031, `move -To Deferred` failed at `Move-Item` (line 769) with "Could not find a part of the path", after it had already written the `Doing -> Deferred` Log line, so the task stayed in `Doing` with a Log line for a move that did not happen. Creating the folder by hand and moving again worked.

## Acceptance criteria

- [ ] On a scratch board with no `Tasks/Deferred` folder, `move -To Deferred` creates the folder and moves the task.
- [ ] A move that fails leaves the task file without a new Log line.

## Notes

- Interactive only: `task-board.ps1` is a guard file that no lane may change. `lane: no` stays for the life of this task.

## Log

- 2026-12-16: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
