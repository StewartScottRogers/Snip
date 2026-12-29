---
id: BL-1016
title: On macOS, a snip-mcp worker whose collector breaks does not end: the memory-limit integration test times out
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp]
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

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 911cbc7e 145cb076.
