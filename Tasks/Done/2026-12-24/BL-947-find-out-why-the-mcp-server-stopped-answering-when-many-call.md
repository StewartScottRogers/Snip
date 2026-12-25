---
id: BL-947
title: Find out why the MCP server stopped answering when many calls wrote too much on Windows
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-947 — Find out why the MCP server stopped answering when many calls wrote too much on Windows

## Goal

It is known why `snip-mcp` did not answer within two minutes on GitHub's Windows runner, and if the server or a call can wait for ever, it no longer does.

## Context

Integration run 51670636597 (2026-12-24, commit d1fb4642, windows-latest): `SnipMcp_CallsThatWriteTooMuch_AreStoppedAndTheNextCallIsAnswered`
passed its limit of 120 s and ended after 145.8 s. The log does not say which step waited: the first calls, the 40 sent at once, the
last one or the end of input. In the two Windows runs before it (51644978602, 51652059498) and in the Linux job of the same run, all 14 tests of
the assembly took 15 to 21 s together, beside the same two long test projects (`Snip.Api.AotConsumer`, `Snip.Api.Debugging`), so a busy
runner alone does not explain it well. Nothing under `Hosts/Mcp` changed between commit 5078e42e, which passed, and d1fb4642. The cause is not known.

Each call runs in a process of its own (ADR-0353), at most 16 at once (ADR-0348), and is stopped when it writes too much. So look at how a
stopped call's process ends, who still holds its pipes, and the processes kept ready. BL-945 measured on Windows that a process started on
one thread can inherit the pipe handles of one started on another, which then never closes; whether that applies here was not checked.

## Acceptance criteria

- [x] Notes hold a measurement on Windows of this test's steps repeated, alone and on a busy computer: how many runs, how many did not end, and what the server and the call processes waited on.
- [x] If the server or a call can wait for ever, the cause is fixed and a test pins it; if that was not shown, Notes say what was ruled out and how.
- [x] When the test passes its limit, its failure message says which step waited and which calls were unanswered, with the server's standard error.
- [x] The test's time limit is not raised and no retry is added.
- [x] `Measure-CodeQuality.ps1` passes every gate for each library changed.

## Notes

**Cause: not proven, but no wait without end was found.** The likeliest cause is a runner that starts new processes too slowly for the 120 s. The test can pass its limit in that way with every call answered, which
was measured on Windows. GitHub's runner itself was not measured. No library changed, so `Measure-CodeQuality.ps1` has nothing to measure.

**It is not rare.** Of 16 Windows runs of 2026-12-24 whose logs were read, 14 show this assembly's result: 10 passed in 15 to 22 s and 4 failed after 2 min 17 s to 4 min (jobs 159659590173, 159659819351, 159678212999, 159721863211).
This test failed in all four, and `SnipMcp_InitializeListAndCallFind_AnswersEachAndExitsWhenInputEnds`, which sends too little to be stopped, in one of them too. What the failed logs show:

- The whole runner stalled, not only this test. In run 51670636597, a test project without any Integration test needs a median of 1.4 s to say so; while this test ran, two needed 23 and 38 s. In job
  159659590173 printing this one failure took a minute. After its limit the test still took up to 35 s to end.
- In all four the assembly ended 1 to 20 s after the native AOT test project (`Snip.Api.AotConsumer`) had, whether that took 144 or 252 s. Passing runs were over long before.
- The other 13 tests did not take 34 s one after another: tests run side by side, so that difference says nothing about them.
- Both Miller failures of BL-939 (run 51652059498) also ended within such a stall: a project without tests took 71 s then.

**Measured on Windows**, on a computer about 90% busy, with a program that repeats the test's own steps and takes the installed-runtime build, as the test does. 233 runs, none that did not end, no wrong answer:

| Runs | Condition | Seconds for one run |
|---|---|---|
| 80 | one at a time | median 4.1, longest 14.4 |
| 120 | three at once, all held to 4 processors | medians 26 to 29, longest 50 |
| 5 | first try; its first run was the build's first start | 66, the first answer after 64; the others about 4 |
| 12 | first start of three fresh builds, four at once on 4 processors | 117, 85, 85 |
| 12 | the same builds again | 46 to 50, 20 to 22, 27 |
| 4 | first start of a fresh build, four at once on 4 processors beside one native AOT publish | **120.6 to 122.4** |

So the limit was passed only by slow starts: in the last row the first answer took 85 s and the 40 calls 30 s, as BL-743 found for `snip.exe`. No run passed a limit without ending, so there was no wait to look into.
Against this explanation: a passing CI run is also the first start of its build and takes 20 s, so the runner is not always slow at it. What makes it slow in some runs is not known; the AOT compiler took at
least 2.6 GB here, and two test projects publish on the runner, so memory is one guess.

Ruled out, and how:

- **A neighbour that holds a stopped call's pipe** (BL-945's case). The server starts every process with `Process.Start`, which does not let two starts overlap. 8 threads started short programs beside ones that lived
  for 5 s, all three streams redirected: the output of 2,487 short ones ended within 2 ms of their end.
- **The test and the server each waiting for the other to read.** The test sends 40 calls before it reads. The send ended in 0.05 s at most, also with 120 calls.
- **The processes kept ready.** Read, not measured: a taken worker is always started, one that has ended is replaced, and the server closes a waiting one's input by ending.

**What changed** is the tests' `McpServerProcess`: a wait that is given up now fails with the step, the unanswered calls, the server's standard error and state, when each call was sent and answered, the memory in
use, each process that may answer a call, and the busiest processes. Seen by setting the limit to 3 s for one run. The limit is 120 s as before and nothing is retried, so **CI can fail this way again**; its message then tells
which it is. Late answers one after another, with busy or `Ready` processes, are a slow runner. One call process that stays, with no new answers while others are quick, is a hang. `Executive` alone proves nothing (BL-743).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e98a01d4 37d00f2e 225c688d 7d42900a 55c6bf00.
- 2026-12-24: Doing -> Done. Cause not proven: 233 repeats on Windows all ended, and slow first starts alone pass the 120 s; a test given up now says which step and calls waited, and what the computer did.
