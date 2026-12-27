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
completed: 2026-12-26
---
# BL-882 — Compare snip disk with gdu on macOS with a pipe, socket or device as a root

## Goal

The macOS job of the Integration tests workflow compares `snip disk` with the pinned gdu 6.0.0 on a named pipe, a socket and a device given as a root.

## Context

BL-869 brought gdu to that job and let every gdu comparison that can run on macOS run there, but `GduPipeRootDifferentialTests` was held by BL-861, so it still runs on Linux alone. macOS has `mkfifo`, Unix sockets and `/dev/null`. The socket's path must be shorter than 104 bytes, and the temporary directory of macOS is long: check `Path.Join(directory, "sock")` first. No Mac is at hand, so the proof is the log of the macOS job, whose last step names every test that passed.

## Acceptance criteria

- [x] In a run on GitHub, the macOS job's log names the rows of `PipeSocketOrDeviceRoot_IsAsGduHasIt` as passed, or each row that failed has a fix or a task.
- [x] A row that cannot run on macOS has a condition with its reason beside it.

## Notes

- 2026-12-26: Integration run 52048632699 at 6325219d, job "Integration tests (macos-latest)", names all 26 rows as passed, the `sock` roots among them. No row needs a condition.

- The test class now runs on Linux and macOS; Windows stays out (no `mkfifo`, no `/dev/null`), with that reason beside the condition. No row has a condition of its own: none has run on macOS yet.
- Socket path on a macOS runner, worked out and not measured: `$TMPDIR` of the form `/var/folders/xx/<30>/T/` plus `snip-conformance-gdu-pipe-<6>/sock` is about 86 bytes, under 104. A longer one fails every row in `Socket.Bind` or its end point, so the log would show it.
- A row that could differ: `sock` roots. Snip says `Not a directory` for every one, which was measured on Linux only.
- **To finish:** in the log of a job "Integration tests (macos-latest)" that holds this change, the step "Report Integration tests" must name the 26 rows of `PipeSocketOrDeviceRoot_IsAsGduHasIt` as passed. Each row named FAILED needs a fix or a task; one that cannot run on macOS needs a condition with its reason.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 20dfdb34 b044da8c.
- 2026-12-26: Doing -> Blocked. Waits for a macOS Integration tests job on GitHub that holds this change; the coordinating session reads its log for the 26 rows of PipeSocketOrDeviceRoot_IsAsGduHasIt.
- 2026-12-26: Blocked -> Doing. Criteria at claim: 20dfdb34 b044da8c.
- 2026-12-26: Doing -> Done. All 26 pipe, socket and device rows passed on macOS in Integration run 52048632699; no row needs a condition
