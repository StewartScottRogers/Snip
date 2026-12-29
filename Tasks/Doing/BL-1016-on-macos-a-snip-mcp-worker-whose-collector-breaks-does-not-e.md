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
completed:
---
# BL-1016 — On macOS, a snip-mcp worker whose collector breaks does not end: the memory-limit integration test times out

## Goal

A snip-mcp call whose worker reaches its memory limit is answered on macOS, not left waiting.

## Context

Job Pack Snip.Mcp (macos-latest): SnipMcp_WorkerWhoseCollectorBreaks_EndsAtTheBreakpointWithNoAnswer (BL-1010, ADR-0577) timed out after 120 s. Find out whether only the test assumes Linux or a real call can hang on macOS. First seen in CI run 52447703107 (commit 3c9e0ae7). The source is the same as in preview.6 (tag v0.1.0-preview.6), so preview.6 has it too: macOS CI jobs of the release commit were cancelled, and the release gate does not run these tests.

## Acceptance criteria

- [ ] - [ ] It is known whether a call can hang on macOS, and if so it is fixed
- [ ] The test passes in CI on macOS, or says why it does not apply there

## Notes

- `touches` widened to Documentation/Planning/Decisions for ADR-0580; BL-1015 does not name it.
- The failing test runs the framework-dependent build. By the runtime's source (release/10.0), CoreCLR on macOS takes the breakpoint on a Mach exception port before the signal; `PAL_MachExceptionMode=2` leaves breakpoints out. The shipped native AOT server registers no such port. Neither was run on a Mac by hand.
- CI run 52530760372: still not ended with `PAL_MachExceptionMode=2` (19.0 s of processor time in 120 s). The claim that preview.6 should not hang is withdrawn: not known. The test now writes `ps` and `sample` output of a stuck worker on macOS, with and without the server's youngest generation settings.
- The server now also ends any call after 2 hours (ADR-0580), so a worker that spins is bounded whatever its runtime does.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
- 2026-12-29: Doing -> Blocked. Fix pushed in 60836391; waiting for the job Pack Snip.Mcp (macos-latest) of a CI run that holds it (queued as run 52528689778). Whoever sees it pass ticks both criteria and moves this to Done.
- 2026-12-29: Blocked -> Backlog. Still failing on macOS with the fix: CI run 52530760372 (commit 8d15db85), the worker did not end in 120 s and had used 19.0 s of processor time.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
- 2026-12-29: Doing -> Blocked. Waiting for queued macOS runners: branch feature/merge-candidate-ba6590d6, Integration tests run 52544926243 and CI run 52544926260. Its log gives the stacks of a stuck worker (ba6590d6) and, from a diagnostic commit not for merging, whether a native AOT worker ends.
- 2026-12-29: Blocked -> Backlog. Diagnostic run 52544926243 is in: the non-AOT worker sticks in the garbage collector on macOS; the native AOT case did not start.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
