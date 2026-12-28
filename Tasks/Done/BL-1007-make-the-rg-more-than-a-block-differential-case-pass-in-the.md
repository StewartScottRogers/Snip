---
id: BL-1007
title: Make the rg more-than-a-block differential case pass in the macOS integration job
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep, Conformance/Ripgrep]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1007 — Make the rg more-than-a-block differential case pass in the macOS integration job

## Goal

The `more than a block` comparison of `snip search` with `rg` passes on the macOS integration runner.

## Context

Job 161632463256 of run 52266413930 (a `macos-15` runner) is green but the row `more than a block` of `Snip.Conformance.Ripgrep.IntegrationTests` fails. Read its log.

## Acceptance criteria

- [x] The `more than a block` row passes in the macOS Integration job, or a measured difference of rg itself is recorded and the row compares what rg fixes.

## Notes

The cause is in the test, not in `snip search` or `rg`. The tests of the project run three at a time, and on macOS a pipe is made and marked
close-on-exec in two steps, so a program another test started in between kept the read end of rg's standard output: rg's writes then
succeeded and it exited 0. rg alone exited 1 in every run of a probe. Fixed with `[DoNotParallelize]` on the method; nothing it checks changed.

Measured on a `macos-15` runner, on a probe branch `factory/probe-bl-1007` (never merged), 30 runs of the pipe tests each: with the fix every row
passed 30 times; without it `--line-buffered` failed 6 times and `more than a block` 4 times. The Integration tests workflow itself runs after the push.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 33727bab.
- 2026-12-28: Doing -> Done. The row passed 30 of 30 runs on a macos-15 runner with DoNotParallelize; the test beside it no longer keeps the read end of rg's output.
