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
completed:
---
# BL-982 — Make snip list's mount suffix test pass on macOS

## Goal

`Run_ControlsInAMountsSourceAndType_AreEscapedAtATerminalAlone` is right on every system.

## Context

CI run 52076651057 at 083feb82, job "Build and test (macos-latest)": both rows of the test in `EzaTerminalTextTests` find no mount suffix at all
in the output of `snip list -T -M`. From BL-942. Probably `-M` shows mounts only on Linux; confirm in the code, and against eza's documentation for
macOS, before deciding whether the test needs a condition or snip is wrong. No Mac is at hand, so the proof is CI's macOS job.

## Acceptance criteria

- [ ] CI's "Build and test (macos-latest)" job passes the eza unit tests on a commit with the fix.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: ef671fea.
