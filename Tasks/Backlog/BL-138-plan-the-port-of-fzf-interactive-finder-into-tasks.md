---
id: BL-138
title: Plan the port of fzf interactive finder into tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-17
completed:
---
# BL-138 — Plan the port of fzf interactive finder into tasks

## Goal

The interactive finder (snip fuzzy without -f) is planned into tasks on the board, each sized for one run, with the ADRs the plan needs.

## Context

BL-079 ported only fzf's headless mode; without -f snip fuzzy reports not yet ported. The finder needs a terminal: raw input, screen drawing, layout, borders, preview, key bindings, --listen, history, the directory walker (Documentation/Product/Upstreams/Fzf.md, "Options"). Use port-architect and task-planner; the plan decides the part libraries (BCL only, built by hand) and how it is tested without a terminal.

## Acceptance criteria

- [ ] Fzf.md has a section describing the interactive finder's parts and how they are tested.
- [ ] Tasks for every part are filed with the board script, dependencies set, the last one making FzfCommand run the finder when -f is absent.

## Notes

## Log

- 2026-12-17: Created.
