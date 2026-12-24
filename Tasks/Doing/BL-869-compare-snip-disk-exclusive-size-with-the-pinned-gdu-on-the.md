---
id: BL-869
title: Compare snip disk --exclusive-size with the pinned gdu on the macOS Integration runner
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-677]
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-24
completed:
---
# BL-869 — Compare snip disk --exclusive-size with the pinned gdu on the macOS Integration runner

## Goal

The macOS job of the Integration tests workflow compares `snip disk --exclusive-size` with the pinned gdu 6.0.0 on APFS clones.

## Context

Filed by BL-677. **Question for Stewart:** may the macOS Integration job download the pinned gdu? BL-804 was approved for Linux only, and BL-814 asks the same for jq. If yes, assign this to Claude. It also starts the other gdu comparisons on macOS, which have never run there, so expect differences to file.

The SHA-256 of `gdu_darwin_arm64.tgz`, as GitHub gives it for the release asset, is 7c149764a74b7d153a0d192109fa6d35162ccaaa517e5661816949ff1c1b1933. Record it first, as the workflow does for the Linux assets (ADR-0015).

## Acceptance criteria

- [ ] In a run on GitHub, the macOS job's log shows gdu 6.0.0 installed and `ExclusiveSize_SharedExtents_MatchesGdu ("temporary")` compared, not skipped.
- [ ] ADR-0264 says what was measured, and each other gdu difference on macOS has a task.

## Notes

- 2026-12-24: Stewart approved it: the macOS Integration job may download the pinned gdu 6.0.0. The approval is for gdu only; jq has its own (BL-814).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 038815f0 7a673397.
