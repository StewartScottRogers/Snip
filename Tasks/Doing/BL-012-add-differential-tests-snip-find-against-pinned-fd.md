---
id: BL-012
title: Add differential tests: snip find against pinned fd
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-010, BL-011]
touches: [Snip.Conformance.Fd.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed:
---
# BL-012 — Add differential tests: snip find against pinned fd

## Goal

Every slice option of `snip find` is proven against fd 10.5.2 on the same fixture.

## Context

Create `Conformance/Fd/Snip.Conformance.Fd.IntegrationTests` with the new-project skill. Tests carry [TestCategory("Integration")] and skip with a clear message when fd is not installed.

## Acceptance criteria

- [ ] One differential test per option in Documentation/Product/Upstreams/Fd.md passes on Windows, Linux and macOS in CI.
- [ ] Known differences, if any, are listed in `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` with a reason.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: c5d3b153 4063fb6f.
