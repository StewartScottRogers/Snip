---
id: BL-972
title: Expect the resolved temporary folder in snip search's two tests that fail on macOS
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/Logging/SkippedFilesLogTests.cs]
requirement: none
created: 2026-12-26
completed:
---
# BL-972 — Expect the resolved temporary folder in snip search's two tests that fail on macOS

## Goal

The two `Snip.Ripgrep.UnitTests` tests that fail on macOS pass on Windows, Linux and macOS.

## Context

CI on `master` at 115f6128 (run 51794619617, 2026-12-25) failed in "Build and test (macos-latest)"; every Windows and Linux job passed. The two failures:

- `IgnoreFilesTests.Run_BadLineAboveTheRoots_IsReportedOnceAndExits2`: expected `rg: /var/folders/...`, got `rg: /private/var/folders/...`.
- `SkippedFilesLogTests.Debug_FilesAboveARoot_AreReadOnceWhileRgHoldsThem`: expected 5 parts split at the opened file's name, got 1.

Both build the expected path from `RipgrepFixture.Root`, which starts at `Path.GetTempPath()`. On macOS `/var` is a link to `/private/var`, and snip prints the resolved path of an ignore file above the roots. The likely fault is the tests' expected path, not snip; confirm that against the pinned rg on macOS (the integration job) before changing either.

## Acceptance criteria

- [ ] Both tests pass in CI's "Build and test" job on Windows, Linux and macOS.
- [ ] The Notes say what the pinned rg prints on macOS for an ignore file above the roots when the folder is reached through a link.

## Notes

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: fbddfde5 53fc3ea0.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: fbddfde5 53fc3ea0.
