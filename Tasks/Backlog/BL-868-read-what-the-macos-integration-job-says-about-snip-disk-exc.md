---
id: BL-868
title: Read what the macOS Integration job says about snip disk --exclusive-size
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-677]
touches: [Documentation/Planning/Decisions/ADR-0264-snip-disk-measures-exclusive-size-after-the-walk-and-opens-no-link-pipe-or-device.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSharedExtentsDifferentialTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ExclusiveUsage/PrivateSizeReader.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-868 — Read what the macOS Integration job says about snip disk --exclusive-size

## Goal

ADR-0264 states what a Mac answered for `snip disk --exclusive-size` on APFS clones.

## Context

BL-677 wrote `GduSharedExtentsDifferentialTests`; its row `temporary` of `ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays` runs on macOS without gdu and checks `snip disk` against what APFS should answer: a whole clone shares everything, a file alone or whose original is deleted owns everything. When it was finished, macOS runners were so short that no job had run it. The run can be green with failed tests, so read the job's log: `gh api --allow-escape-sequences repos/{owner}/{repo}/actions/jobs/<id>/logs`. A passed test is not named there, a skipped or failed one is. The comparison with gdu itself needs BL-869.

## Acceptance criteria

- [ ] ADR-0264 names what a finished macOS Integration job measured, and `PrivateSizeReader` no longer says that no Mac has run it.
- [ ] A difference found is corrected in `snip disk` or in what the test expects, with the reason in ADR-0264.

## Notes

## Log

- 2026-12-24: Created.
