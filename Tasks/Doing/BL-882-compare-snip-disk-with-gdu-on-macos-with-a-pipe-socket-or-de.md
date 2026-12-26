---
id: BL-882
title: Compare snip disk with gdu on macOS with a pipe, socket or device as a root
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-861, BL-869]
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduPipeRootDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-882 — Compare snip disk with gdu on macOS with a pipe, socket or device as a root

## Goal

The macOS job of the Integration tests workflow compares `snip disk` with the pinned gdu 6.0.0 on a named pipe, a socket and a device given as a root.

## Context

BL-869 brought gdu to that job and let every gdu comparison that can run on macOS run there, but `GduPipeRootDifferentialTests` was held by BL-861, so it still runs on Linux alone. macOS has `mkfifo`, Unix sockets and `/dev/null`. The socket's path must be shorter than 104 bytes, and the temporary directory of macOS is long: check `Path.Join(directory, "sock")` first. No Mac is at hand, so the proof is the log of the macOS job, whose last step names every test that passed.

## Acceptance criteria

- [ ] In a run on GitHub, the macOS job's log names the rows of `PipeSocketOrDeviceRoot_IsAsGduHasIt` as passed, or each row that failed has a fix or a task.
- [ ] A row that cannot run on macOS has a condition with its reason beside it.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 20dfdb34 b044da8c.
