---
id: BL-1010
title: Find why snip-mcp left a call unanswered for 300 s on Linux beside calls that hold too much
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Hosts/Mcp, CommandLine, Shared]
requirement: none
created: 2026-12-28
completed:
---
# BL-1010 — Find why snip-mcp left a call unanswered for 300 s on Linux beside calls that hold too much

## Goal

`snip-mcp` answers every ordinary call while others hold too much, on Linux.

## Context

Commit c321bbce: `SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull` stopped after 300 s with one request unanswered, both in the Linux integration job 161825568913 of run 52323980435 and in `Pack Snip.Mcp (ubuntu-latest)`, job 161825568842 of run 52323980460. The server had used 0.7 s of processor time, so it waits rather than works.

## Acceptance criteria

- [ ] The cause is named in the task, `SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull` passes repeatedly on Linux, and a test fails without the fix.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 500eb838.
