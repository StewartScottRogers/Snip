---
id: BL-239
title: Port jq's path expressions and assignment operators into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths]
requirement: none
created: 2026-12-17
completed:
---
# BL-239 — Port jq's path expressions and assignment operators into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator evaluates path(f) and every assignment operator (=, |=, +=, -=, *=, /=, %=, //=) as jq-1.8.2 does, including the 'Invalid path expression' errors.

## Context

Paths mode in the engine (BL-243): a path-tracking evaluation where ., .a, .[n], .[a:b], .[], .., getpath, select-style filters, if, //, reduce/foreach and first/last-style calls yield paths, and anything else raises `Invalid path expression with result X`. Assignment follows builtin.jq's _modify/_assign definitions; it needs setpath/delpaths primitives, which the evaluator keeps internal (the user-facing setpath/delpaths builtins are BL-218 in Snip.Jq.Builtins.Paths, which may reuse them). Code in Paths, tests in Paths; if the engine needs a hook for path mode, keep it to Engine files BL-243 created and note it. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [ ] path(f) and each assignment operator have unit tests whose expected output was measured from jq-1.8.2, including `Invalid path expression` errors and |= empty deleting.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f3afe5c1 afa6a2f6.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f3afe5c1 afa6a2f6.
