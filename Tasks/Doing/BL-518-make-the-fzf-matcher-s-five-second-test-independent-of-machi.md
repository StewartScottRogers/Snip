---
id: BL-518
title: Make the fzf matcher's five-second test independent of machine load
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Session.UnitTests/Matching/FzfMatcherTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-518 — Make the fzf matcher's five-second test independent of machine load

## Goal

FzfMatcherTests.Reset_HundredThousandItemsAndAChangedQuery_FinishesWithinFiveSeconds fails only when the matcher itself is slow, not when the machine is busy.

## Context

The test asserts under 5 seconds of wall time for two queries over 100,000 items. On 2026-12-22, with ten agents building on one PC, it took 7.5 s and 9 s in two full fast runs; its project passed alone both times. Neither change under test touched fzf. Raising the limit would hide a real slowdown, so measure something load does not change (for example items scored, chunks rescanned, or time against a baseline taken in the same run).

## Acceptance criteria

- [ ] The test passes five times in a row while every processor is busy, and the measured result is under Notes.
- [ ] It still fails when the matcher is made to rescan the list needlessly; the deliberate break tried is under Notes and not committed.
- [ ] The checks on both queries' results stay as strict as they are now.
- [ ] dotnet build is clean and the fast tests are green.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: bebb92bd 4d3ec998 96a02545 afa6a2f6.
