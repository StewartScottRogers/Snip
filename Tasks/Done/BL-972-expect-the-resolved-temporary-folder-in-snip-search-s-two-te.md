---
id: BL-972
title: Expect the resolved temporary folder in snip search's two tests that fail on macOS
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepFixture.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/Logging/SkippedFilesLogTests.cs]
requirement: none
created: 2026-12-26
completed: 2026-12-27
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

- [x] Both tests pass in CI's "Build and test" job on Windows, Linux and macOS.
- [x] The Notes say what the pinned rg prints on macOS for an ignore file above the roots when the folder is reached through a link.

## Notes

- 2026-12-26: The fault was the tests' expected path; snip is unchanged. `RipgrepFixture.RealRoot` is the fixture's folder with every link followed, and both tests now expect it. `touches` gained `RipgrepFixture.cs` for that; no other task in Doing names it.
- 2026-12-26: Measured on Linux with the pinned rg 16.0.0 (its recorded SHA-256 matched), in a folder reached through a link in its path, as macOS's `/var` is a link to `/private/var`. For an ignore file above the roots rg names the real path, in the error (`rg: /real/folders/T/fix/tree/.ignore: line 1: ...`, exit 2), in `opened gitignore file:` and in `from: Some(...)`. It does so for relative and absolute search paths; the listed files keep the path as given. snip gave the same lines and exit codes.
- 2026-12-26: With the temporary folder behind that link, the old tests failed on Linux with the two failures macOS CI showed, and the new ones pass: `Snip.Ripgrep.UnitTests` 773 passed, 0 failed, 9 skipped, and the same with a plain temporary folder. `SearchPathThroughALink_MatchesRg` and `RipgrepLogDifferentialTests` behind the link: 40 passed, 0 failed, 1 skipped.
- 2026-12-26: Not measured on macOS. A green macOS Integration job is no evidence: that runner does not install rg, so in run 51790654236 the ripgrep differential project skipped 563 of its 565 tests. By the Linux measurement rg should print `/private/var/folders/...` there, as snip does, but that is inferred.
- 2026-12-26: Criterion 1 needs a "Build and test (macos-latest)" job that passed on a commit with this change. Criterion 2 needs the pinned rg run on macOS: one `ripgrep` line under `'Darwin arm64'` in `.github/integration/Install-PinnedUpstreams.ps1` (BL-814 is changing that file) makes `SearchPathThroughALink_MatchesRg` compare there. Stewart approves each program that runner downloads (ADR-0015), and for macOS rg is not approved yet.
- 2026-12-26: Criterion 1 is met: CI run 52066171456 at df1094e7 passed, "Build and test (macos-latest)" among its jobs. Only criterion 2 is left, and it waits for Stewart to approve the pinned rg on the macOS Integration runner.
- 2026-12-27: Measured on macOS, Integration run 52117122955 at d8fad863 with the pinned rg 16.0.0: `SearchPathThroughALink_MatchesRg` passed all six rows, comparing byte for byte with bad ignore files above the roots and the temporary folder behind `/var`, so for an ignore file above the roots rg prints what snip prints, as measured on Linux. The one failure of 620, `--debug --version`, is rg's ARM feature lines against the x64 text snip prints: noted in KnownDifferences.txt, and that row is now Inconclusive off x64.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: fbddfde5 53fc3ea0.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: fbddfde5 53fc3ea0.
- 2026-12-26: Doing -> Blocked. The fix is in and passes on Windows and Linux; it waits for a passed macOS 'Build and test' job (GitHub's runners), and for Stewart to approve the pinned rg on the macOS Integration runner so that its text can be measured there.
- 2026-12-27: Blocked -> Doing. Criteria at claim: fbddfde5 53fc3ea0.
- 2026-12-27: Doing -> Blocked. Stewart approved the pinned rg on macOS (2026-12-27) and it is pushed (d8fad863); waits for a macOS Integration run to print what rg says
- 2026-12-27: Blocked -> Doing. Criteria at claim: fbddfde5 53fc3ea0.
- 2026-12-27: Doing -> Done. Measured on macOS in Integration run 52117122955
