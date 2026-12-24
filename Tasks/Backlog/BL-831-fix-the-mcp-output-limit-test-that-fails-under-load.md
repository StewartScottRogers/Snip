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
completed:
---
# BL-831 — Fix the MCP output limit test that fails under load

## Goal

`CallTool_CommandSwallowsTheExceptionAndRunsUntilCancelled_IsCancelled` passes on a saturated computer, with its assertions as strict as now.

## Context

Added by BL-810. It failed once, at `Assert.IsTrue(result.IsError)` after 71 seconds, when `Integrate-Task.ps1` ran 29 test projects for BL-650, which changes no MCP code. Alone it then passed three times out of three, in under 0.3 seconds each. Not proven, but likely: the command writes from `Task.Run`, which waits for a free thread-pool thread; if none comes before the test's own time limit cancels the call, the output limit was never passed. A thread of its own, as `CallTool_ThreadsWriteToBothStreamsWithoutEnd_AreAllStopped` uses, would not wait.

## Acceptance criteria

- [ ] Notes say what made the test fail, shown by making it fail on purpose (such as with the thread pool kept busy).
- [ ] With that same load the test passes, and its time limit is not raised.
- [ ] No assertion is removed or weakened, and `Snip.Mcp.UnitTests` passes.

## Notes

## Log

- 2026-12-24: Created.
