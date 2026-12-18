---
id: BL-241
title: Port jq's builtin.jq definitions into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Prelude, Original/Jq/Snip.Jq.Evaluator.UnitTests/Prelude]
requirement: none
created: 2026-12-17
completed:
---
# BL-241 — Port jq's builtin.jq definitions into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator loads jq-1.8.2's src/builtin.jq definitions (map, select, recurse, in, inside, first, last, nth, until, while, repeat, limit, any, all, flatten, range/1 and /3, walk, isvalid, add/1, INDEX, IN, combinations, splits, and the rest of the file not owned by a Builtins.* task) so programs can call them.

## Context

Translate src/builtin.jq at tag jq-1.8.2 into a prelude the engine compiles once and binds before the user's program, in Prelude; tests in Prelude. Definitions whose family is owned by a Builtins.* task (BL-216 Strings, BL-217 Math, BL-218 Paths, BL-219 Dates) stay with that task: check their Goal lines first. `builtins` lists each definition once, as jq does. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [ ] Every builtin.jq definition this task owns has a unit test whose expected output was measured from jq-1.8.2.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9c676a90 afa6a2f6.
