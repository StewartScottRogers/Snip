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
completed: 2026-12-28
---
# BL-1010 — Find why snip-mcp left a call unanswered for 300 s on Linux beside calls that hold too much

## Goal

`snip-mcp` answers every ordinary call while others hold too much, on Linux.

## Context

Commit c321bbce: `SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull` stopped after 300 s with one request unanswered, both in the Linux integration job 161825568913 of run 52323980435 and in `Pack Snip.Mcp (ubuntu-latest)`, job 161825568842 of run 52323980460. The server had used 0.7 s of processor time, so it waits rather than works.

## Acceptance criteria

- [x] The cause is named in the task, `SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull` passes repeatedly on Linux, and a test fails without the fix.

## Notes

**A product fault, in the server's call process (ADR-0577).** The server was waiting, but the call's worker was not: in both CI logs
it had used 182 and 292 s of processor time. It is a livelock at the heap limit. The worker ends at its first failed allocation from a
handler of first chance exceptions, and the runtime allocates the exception and the handler's arguments before it calls it. At the limit
those allocations fail too, each after a full compacting collection, so the handler was never reached. CallWait saw processor time used
and did not end it. Not the server's thread pool, not a lost request, and not the test.

- `dd7bad43` (BL-998, UnixSpawn) is not the cause: the workers are started with `Process.Start`. Nothing under `Hosts/` changed since
  `ecb9c9e6`, and **0.1.0-preview.5 has the fault**: it hung in the same way, run 202 of one of four probes.
- Reproduced on Linux in a container held to four processors, four probes beside each other sending the test's six calls: 3 hangs in
  about 1,800 runs before the fix, none in 150 runs one at a time. Stacks of a hung worker (gdb, the runtime's symbols): two threads in
  full collections from `allocate_soh`, one inside `DeliverFirstChanceNotification` / `GetBestOutOfMemoryException`.
- With the fix: no hang in 1,769 runs of the same four probes. At 1 in 600, the measured rate, none in that many has a chance of 5%.
  Workers run directly end with 5 at each of ten limits from 32 to 900 MB, also published as native AOT, where 86 came before.
- **Windows has it too**: the same four probes against the unfixed server left a call unanswered for 60 s in 22 of 1,000 runs; some
  were answered within the next 120 s. So the fix is on every platform: on Windows the worker ends with the breakpoint's status.
  CI never showed it there.
- `SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull` passed 40 times in a row on Linux, and 10 more with the final code.
- The test that fails without the fix is `SnipMcpServerMemoryLimitTests` (both fail on Linux without it); the hang itself is too rare
  to be a test of its own.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 500eb838.
- 2026-12-28: Doing -> Done. The collector now ends a call's worker at its first failed allocation (ADR-0577)
