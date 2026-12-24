---
id: BL-912
title: Keep the themes bat keeps when snip view cache --build meets a bad one
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/UserFiles, Original/Bat/Snip.Bat.UnitTests/UserFiles, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatCacheDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-912 — Keep the themes bat keeps when snip view cache --build meets a bad one

## Goal

`snip view cache --build` with a theme file it cannot read keeps the themes that bat 0.27.0 would keep, and the test of it gives the same result every time.

## Context

On GitHub's Linux runner the rows `a bad theme` and `a bad theme, blank` of `BatCacheDifferentialTests.Steps_MatchBat` failed in Integration runs 51603428919 (41447085) and 51624603237 (36c9d09e), and passed in 51599868229, whose files are the same as 41447085's. The folder holds `a.tmTheme`, which is good, and `b.tmTheme`, which is not; snip lists the theme of `a`, bat does not. Likely cause, not confirmed: bat reads the folder in the order the disk gives and stops at the first bad file, and that order differs from one ext4 file system to the next; snip sorts the names (`SourceFileSearch`).

## Acceptance criteria

- [ ] Notes say what bat does, measured with the bad file first and last in the disk's own order.
- [ ] snip follows it, or sorts on purpose with the reason in `KnownDifferences.txt`; syntaxes are looked at too.
- [ ] Both rows give the same result whatever order the disk gives: shown on two file systems or two orders in Linux.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 44dd5d37 d83f48a7 d66a4521 8374a2f7.
