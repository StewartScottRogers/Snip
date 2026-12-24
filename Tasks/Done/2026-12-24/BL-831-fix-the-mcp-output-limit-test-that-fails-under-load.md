---
id: BL-831
title: Fix the MCP output limit test that fails under load
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueOutputLimitTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-831 — Fix the MCP output limit test that fails under load

## Goal

`CallTool_CommandSwallowsTheExceptionAndRunsUntilCancelled_IsCancelled` passes on a saturated computer, with its assertions as strict as now.

## Context

Added by BL-810. It failed once, at `Assert.IsTrue(result.IsError)` after 71 seconds, when `Integrate-Task.ps1` ran 29 test projects for BL-650, which changes no MCP code. Alone it then passed three times out of three, in under 0.3 seconds each. Not proven, but likely: the command writes from `Task.Run`, which waits for a free thread-pool thread; if none comes before the test's own time limit cancels the call, the output limit was never passed. A thread of its own, as `CallTool_ThreadsWriteToBothStreamsWithoutEnd_AreAllStopped` uses, would not wait.

## Acceptance criteria

- [x] Notes say what made the test fail, shown by making it fail on purpose (such as with the thread pool kept busy).
- [x] With that same load the test passes, and its time limit is not raised.
- [x] No assertion is removed or weakened, and `Snip.Mcp.UnitTests` passes.

## Notes

- Cause shown with the thread pool kept busy by 3,000 waiting items: the write was still queued when the test's own limit cancelled the call, and the test failed after 66 s at the same assertion. With the write on a thread of its own it passes under that load. The load itself was a temporary test, not kept.
- No time limit or assertion changed. No other MCP test used the pool this way. `Snip.Mcp.UnitTests`: 114 of 114.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e52aee66 546f866b 6f17060f.
- 2026-12-24: Doing -> Done. the write has a thread of its own, so a busy pool cannot hold it back.
