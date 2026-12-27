---
id: BL-981
title: Report a file followed by .. in snip search on macOS as rg does
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Documentation/Planning/Decisions/ADR-0494-snip-search-resolves-a-path-up-to-its-last-parent-component.md]
requirement: none
created: 2026-12-27
completed: 2026-12-27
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

- [x] CI's "Build and test (macos-latest)" job passes the ripgrep and fd unit tests on a commit with the fix.

## Notes

- Fix landed: `RealPathOf` asks `stat` first and gives no real path where it refuses, so nothing depends on `realpath` refusing `file/..` (ADR-0494,
  widened `touches`). Linux (SDK 10.0.405 container): all 821 run `Snip.Ripgrep.UnitTests` pass; 13 skipped. macOS is unproven until CI runs.
- `snip find` needs no change for search paths: `FdSearchRoots` checks them with `stat` before any `realpath` (read, not run on macOS).
- Linux run of `Snip.Fd.UnitTests`: one failure from BL-931, filed as BL-983; it keeps CI's Linux and macOS jobs red until fixed.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: b91ddcf5.
- 2026-12-27: Doing -> Blocked. Fix committed; waiting for CI's macOS job to pass the ripgrep and fd unit tests (also needs BL-983). No Mac here: tick the criterion from that run.
- 2026-12-27: Blocked -> Doing. Criteria at claim: b91ddcf5.
- 2026-12-27: Doing -> Done. Build and test (macos-latest) passed on 14abb709 in CI run 52084188563
