---
id: BL-856
title: Match a large Go regular expression in Snip.GoRegex about as fast as Go does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/GoRegex/Snip.GoRegex.UnitLibrary, Shared/GoRegex/Snip.GoRegex.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-856 — Match a large Go regular expression in Snip.GoRegex about as fast as Go does

## Goal

A pattern of tens of thousands of instructions is matched by `Snip.GoRegex` in a time near Go's.

## Context

Found by BL-671. An `-X` file of 1,000 lines `(a*)*(a|a)*(a+)+b`, over 300 directories of about 60 letters `a`, took gdu 6.0.0 0.5 seconds and `snip disk` 60 (Release, on a busy computer). 3,000 times `(.*a)` in one line took 0.2 and 4.4 seconds. The time is in proportion to text and program, as `Snip.GoRegex.UnitLibrary/CLAUDE.md` asks, so nothing hangs, but the factor is over a hundred. Start by finding where the time goes in `GoRegexMachine`. Miller uses the same library.

## Acceptance criteria

- [ ] The Notes hold what the time was spent on, and both cases above measured against gdu before and after.
- [ ] The first case takes at most ten times as long as gdu in a Release build on the same computer, or the Notes say with a measurement why it cannot.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 9b1f126e 06466881 96de3cbe.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 9b1f126e 06466881 96de3cbe.
