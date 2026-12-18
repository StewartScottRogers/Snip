---
id: BL-161
title: Plan the port of fzf interactive finder into tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-161 — Plan the port of fzf interactive finder into tasks

## Goal

The interactive finder (snip fuzzy without -f) is planned into tasks on the board, each sized for one run, with the ADRs the plan needs.

## Context

BL-079 ported only fzf's headless mode; without -f snip fuzzy reports not yet ported. The finder needs a terminal: raw input, screen drawing, layout, borders, preview, key bindings, --listen, history, the directory walker (Documentation/Product/Upstreams/Fzf.md, "Options"). Use port-architect and task-planner; the plan decides the part libraries (BCL only, built by hand) and how it is tested without a terminal.

## Acceptance criteria

- [x] Fzf.md has a section describing the interactive finder's parts and how they are tested.
- [x] Tasks for every part are filed with the board script, dependencies set, the last one making FzfCommand run the finder when -f is absent.

## Notes

Plan: ADR-0161 and Fzf.md "Interactive finder". 46 tasks filed, BL-394 to BL-393; BL-383 wires the finder into FzfCommand.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8a7693ac dc7073f8.
- 2026-12-18: Doing -> Done. Interactive finder planned: ADR-0161, Fzf.md section and 46 tasks BL-394 to BL-393 filed with dependencies
