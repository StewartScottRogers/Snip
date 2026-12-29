---
id: BL-1016
title: On macOS, a snip-mcp worker whose collector breaks does not end: the memory-limit integration test times out
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1016 — On macOS, a snip-mcp worker whose collector breaks does not end: the memory-limit integration test times out

## Goal

A snip-mcp call whose worker reaches its memory limit is answered on macOS, not left waiting.

## Context

Job Pack Snip.Mcp (macos-latest): SnipMcp_WorkerWhoseCollectorBreaks_EndsAtTheBreakpointWithNoAnswer (BL-1010, ADR-0577) timed out after 120 s. Find out whether only the test assumes Linux or a real call can hang on macOS. First seen in CI run 52447703107 (commit 3c9e0ae7). The source is the same as in preview.6 (tag v0.1.0-preview.6), so preview.6 has it too: macOS CI jobs of the release commit were cancelled, and the release gate does not run these tests.

## Acceptance criteria

- [x] - [x] It is known whether a call can hang on macOS, and if so it is fixed
- [x] The test passes in CI on macOS, or says why it does not apply there

## Notes

- Measured on macOS, native AOT, current source (run 52568404834): without a heap limit at start the worker did not end (9.5 GB
  footprint under an 80 MB limit, 101.9 s of processor time); with `DOTNET_GCHeapHardLimit` (5,000,000 bytes) it ended in 0.6 s.
  So the "by source only" below is now measured. The `preview.6` binary itself was not run.

- `touches` widened to Documentation/Planning/Decisions for ADR-0580; BL-1015 does not name it.
- Cause (stacks of CI run 52544926243: 2.5 GB footprint under an 80 MB limit; `gc.cpp` `refresh_memory_limit`): the runtime of
  macOS has no regions, so `GC.RefreshMemoryLimit` reads no new heap limit. No MCP call on macOS had its memory limit, in
  0.1.0-preview.6 too (the native AOT build by source only, not measured). A security fault in a released pre-release.
- Fix (ADR-0580): on macOS each worker is started for its call with `DOTNET_GCHeapHardLimit`. The `PAL_MachExceptionMode`
  setting of the first attempt is removed. Any call is also ended after 2 hours.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
- 2026-12-29: Doing -> Blocked. Fix pushed in 60836391; waiting for the job Pack Snip.Mcp (macos-latest) of a CI run that holds it (queued as run 52528689778). Whoever sees it pass ticks both criteria and moves this to Done.
- 2026-12-29: Blocked -> Backlog. Still failing on macOS with the fix: CI run 52530760372 (commit 8d15db85), the worker did not end in 120 s and had used 19.0 s of processor time.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
- 2026-12-29: Doing -> Blocked. Waiting for queued macOS runners: branch feature/merge-candidate-ba6590d6, Integration tests run 52544926243 and CI run 52544926260. Its log gives the stacks of a stuck worker (ba6590d6) and, from a diagnostic commit not for merging, whether a native AOT worker ends.
- 2026-12-29: Blocked -> Backlog. Diagnostic run 52544926243 is in: the non-AOT worker sticks in the garbage collector on macOS; the native AOT case did not start.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
- 2026-12-29: Doing -> Blocked. Fix pushed in 88333a41; waiting for macOS runners: branch feature/merge-candidate-88333a41, Integration tests run 52568404834 and CI run 52568404851. Its diagnostic commit, not for merging, also measures a native AOT worker with and without the limit at start.
- 2026-12-29: Blocked -> Doing. The macOS result has arrived. Criteria at claim: c04c548e 145cb076.
- 2026-12-29: Doing -> Done. Integration tests on macOS pass the breakpoint and no-limit tests in run 52568404834; a native AOT worker ends with the limit set at start.
