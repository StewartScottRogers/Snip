---
id: BL-981
title: Report a file followed by .. in snip search on macOS as rg does
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-27
completed:
---
# BL-981 — Report a file followed by .. in snip search on macOS as rg does

## Goal

On macOS `snip search needle dir/f.txt/..` reports "Not a directory" and searches nothing, as on Linux.

## Context

CI run 52076651057 at 083feb82, job "Build and test (macos-latest)": `Run_PathTheSystemReachesNothingBy_IsReportedAndNothingElseIsSearched("dir/f.txt/..")`
in `RipgrepSearchRootParentTests` exits 0 and searches `dir/f.txt/../f.txt`, where it must exit 2. From BL-980 (ADR-0494). Probably how the real
path is found on macOS; not confirmed. `snip find` walks the real path in the same way (BL-978, ADR-0489): check it and fix it too if it is wrong,
widening `touches`. No Mac is at hand, so the proof is CI's macOS job.

## Acceptance criteria

- [ ] CI's "Build and test (macos-latest)" job passes the ripgrep and fd unit tests on a commit with the fix.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: b91ddcf5.
