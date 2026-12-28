---
id: BL-1004
title: Name the zone before its first transition as macOS jq does (LMT)
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests]
requirement: none
created: 2026-12-28
completed:
---
# BL-1004 — Name the zone before its first transition as macOS jq does (LMT)

## Goal

On macOS, `snip json` names a time before a zone's first transition as jq does.

## Context

The macOS Integration job of run 52239487864 (commit 67267fc8) is green but holds 5 failures of
`DateBuiltins_OfZoneFilesAndTzStrings_MatchesJqOnLinuxAndMacOS` (BL-596). For 1874 in `America/New_York` jq writes
`-0500 LMT -1` and snip `-0500 EST -1`; `Europe/Dublin` has `LMT` against `GMT`. The failing zones also include `Africa/Monrovia`,
`:Asia/Kolkata` and a POSIX TZ string: read the job log for each. Linux passes, so keep it passing.

## Acceptance criteria

- [ ] All rows of `DateBuiltins_OfZoneFilesAndTzStrings_MatchesJqOnLinuxAndMacOS` pass in the macOS Integration job and still pass on Linux.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: bc228764.
