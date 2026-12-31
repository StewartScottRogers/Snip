---
id: BL-1037
title: Prove every snip diff option has a test that would fail if it did nothing
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1036]
touches: [Original/Diff, Conformance/Diff]
requirement: none
created: 2026-12-31
completed:
---
# BL-1037 — Prove every snip diff option has a test that would fail if it did nothing

## Goal

Every option `snip diff` takes has a test that fails when the option does nothing, with full coverage and a comparison with GNU diff.

## Context

Stage 'test' of CLAUDE.md, 'New commands go one at a time'. BL-1036's SCOPE.md lists the options.

## Acceptance criteria

- [ ] For each option in SCOPE.md marked as taken, a test is named whose expected bytes differ from the output without the option.
- [ ] Each option that changes output has a differential case against the pinned `diff`.
- [ ] `Snip.Diff` and `Snip.Diff.Comparison` are at 100% line and branch coverage, and the fast tests pass.

## Notes

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: a32d40e0 f1e1a6f8 ce1230a3.
