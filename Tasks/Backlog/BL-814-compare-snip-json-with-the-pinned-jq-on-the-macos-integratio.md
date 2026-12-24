---
id: BL-814
title: Compare snip json with the pinned jq on the macOS Integration runner
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-804]
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-23
completed:
---
# BL-814 — Compare snip json with the pinned jq on the macOS Integration runner

## Goal

The macOS job of the Integration tests workflow compares `snip json` with the pinned jq-1.8.2 instead of ending those tests Inconclusive.

## Context

Filed by BL-595. Stewart approved on 2026-12-24 that the macOS Integration job downloads one more tool, the pinned jq. The approval covers jq only.

BL-595 measured jq's macOS date answers on a runner and corrected snip, and the date cases of `JqDifferentialTests` now run on macOS, but only where jq is installed. In that measuring run all date cases took 2 seconds. The SHA-256 of `jq-macos-arm64`, as GitHub gives it for the release asset, is 2d75340ba57a4b4b4c8708a21c2dc8e958a48aaa8bba13b27f77f6e4c0eca07e. Record it first, as the workflow does for fzf (ADR-0015).

## Acceptance criteria

- [ ] In a run on GitHub, the macOS job's log shows jq-1.8.2 installed and the tests of `JqDifferentialTests` compared, not skipped, with the counts under Notes.
- [ ] The `mktime` corners in `JqUnmeasuredAppleMktimeTests` are compared on macOS by a differential case, or corrected to what jq answers, and ADR-0211 says so.

## Notes

- 2026-12-24: GitHub is short of macOS machines, and jobs wait for hours or are given up. Criterion 1 needs a run that really started there.

## Log

- 2026-12-23: Created.
