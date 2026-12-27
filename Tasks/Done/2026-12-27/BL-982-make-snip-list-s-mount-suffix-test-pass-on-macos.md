---
id: BL-982
title: Make snip list's mount suffix test pass on macOS
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.UnitLibrary]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-982 — Make snip list's mount suffix test pass on macOS

## Goal

`Run_ControlsInAMountsSourceAndType_AreEscapedAtATerminalAlone` is right on every system.

## Context

CI run 52076651057 at 083feb82, job "Build and test (macos-latest)": both rows of the test in `EzaTerminalTextTests` find no mount suffix at all
in the output of `snip list -T -M`. From BL-942. Probably `-M` shows mounts only on Linux; confirm in the code, and against eza's documentation for
macOS, before deciding whether the test needs a condition or snip is wrong. No Mac is at hand, so the proof is CI's macOS job.

## Acceptance criteria

- [x] CI's "Build and test (macos-latest)" job passes the eza unit tests on a commit with the fix.

## Notes

- Cause: the test, not snip. It mounted on the unresolved temporary path, macOS reaches `/var` through a link, and `-M` looks a mount up by
  the real path (as measured of eza on Linux; `getfsstat` reports real paths). `-M` is not Linux only: eza's man page says "Linux and Mac only".
- Fix: `EzaFixture.RealPathOf`, used by every mount test. It also covers the `a.txt` and broken-link mounts, which could match nothing on macOS.
- Checked on Windows with `TMP` behind a junction: before the fix, only the two rows of this test fail, as in CI; after it, the eza unit tests
  pass (466 passed, 25 skipped). Nothing is proven on macOS until CI's macOS job runs on the pushed commit.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: ef671fea.
- 2026-12-27: Doing -> Blocked. Fix is in; needs CI's 'Build and test (macos-latest)' job to pass the eza unit tests on a commit with it (no Mac at hand). An interactive or coordinating session can tick the box from that run.
- 2026-12-27: Blocked -> Doing. Criteria at claim: ef671fea.
- 2026-12-27: Doing -> Done. Build and test (macos-latest) passed on 14abb709 in CI run 52084188563
