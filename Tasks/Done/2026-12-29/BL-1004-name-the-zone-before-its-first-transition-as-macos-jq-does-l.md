---
id: BL-1004
title: Name the zone before its first transition as macOS jq does (LMT)
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests, Documentation/Planning/Decisions/ADR-0571-snip-json-keeps-the-name-localtime-last-gave-as-macos-jq-was-measured-to.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-28
completed: 2026-12-28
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

- [x] All rows of `DateBuiltins_OfZoneFilesAndTzStrings_MatchesJqOnLinuxAndMacOS` pass in the macOS Integration job and still pass on Linux.

## Notes

- Two causes (ADR-0571): `%Z` of fields Apple's `mktime` refuses is the name `localtime` last gave for standard time, not the
  zone's present name; and a macOS `TZ` string is standard time until the first change of 1970 (a southern zone's January).
  Unit tests in `JqAppleLocalZoneTests` pin the measured rows of all five failures. The integration test did not change.
- `touches` widened for the ADR and its index row.
- Waiting: the criterion needs the macOS and Linux Integration jobs of a commit holding this change. When both pass, claim,
  tick and move to Done. The job log shows only each row's first difference, so read that run for later ones.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: bc228764.
- 2026-12-28: Doing -> Blocked. The fix is pushed; its criterion needs the macOS and Linux Integration jobs of that commit, which only CI can run. The coordinating session ticks it and moves it to Done when they pass.
- 2026-12-28: Blocked -> Backlog. Stewart asked on 2026-12-28 to move the blocked tasks to the backlog and do them
- 2026-12-28: Backlog -> Doing. Verifying on a macos-15 runner Criteria at claim: bc228764.
- 2026-12-28: Doing -> Done. Passed in the macos-15 job 161632463256 of run 52266413930
