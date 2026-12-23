---
id: BL-737
title: Open a device such as /dev/null for snip disk's --log-file on Linux and macOS
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduTruncatedFile.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-737 — Open a device such as /dev/null for snip disk's --log-file on Linux and macOS

## Goal

`snip disk --log-file /dev/null` opens the device on Linux and macOS, as gdu does, instead of failing with `Invalid argument`.

## Context

CI run 51370613620 (`fd5227d2`, Build and test, ubuntu-latest) failed `GduTruncatedFileTests.Open_NullDevice_Opens` with
`open /dev/null: Invalid argument : '/dev/null'`. BL-285 (`330e3214`) added the code. `GduTruncatedFile.Empty` takes a device to be
a stream that cannot seek, which holds for `nul` on Windows; on Linux .NET says `/dev/null` can seek, and the system refuses to cut it.
A device has length 0, so cutting only a file that has a length covers both.

## Acceptance criteria

- [ ] Every test of `GduTruncatedFileTests` passes on Linux (in the .NET SDK container) and on Windows, with no test changed or skipped.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Gdu.UnitLibrary` passes.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 18bef161 f9d396ca.
