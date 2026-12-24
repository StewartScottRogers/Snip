---
id: BL-928
title: Sort the open tasks by the rule of what becomes a task
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed:
---
# BL-928 — Sort the open tasks by the rule of what becomes a task

## Goal

Every task in `Backlog` and `Deferred` passes the rule of ADR-0395, and what does not is a line in `KnownDifferences.txt`.

## Context

Stewart adopted the rule on 2026-12-24 and asked for the board to be sorted by it. On that day 91 tasks were in Backlog and 209 in Deferred; about 1.5 new ones came for each one finished. Read the rule in `.claude/skills/task-board/SKILL.md`, "What becomes a task".

Read each task file, not only its title. A task that fails the rule is not deleted: its difference goes into the list, and the file moves with the board script and a reason that names ADR-0395. Say in Notes where such tasks end up, so that they do not count as open work. Tasks about our own tools and tests stay when they protect a result, such as a test that fails now and then. Tasks of one cause become one. In doubt, keep the task. BL-919 and BL-915 are High and stay.

## Acceptance criteria

- [ ] Notes give the counts before and after: kept, merged into another, and turned into a line in the list, by state and priority.
- [ ] Each task that was not kept has its line in `KnownDifferences.txt`, or a reason why it needs none.
- [ ] No task about security, lost data, a crash or a hang was dropped: a second reader checked the dropped ones against the rule.
- [ ] `/task-check` finds no problem on the board.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 8bf8da08 980d9417 c5f909fa cd0b6e9a.
