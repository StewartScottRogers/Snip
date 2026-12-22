---
id: BL-503
title: Fix flaky test Reload_ACommandThatFails_SaysSoUntilTheNextReloadIsAskedFor in Snip.Fzf.Finder.UnitTests
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitTests/Execution/FzfReloadsTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Execution]
requirement: none
created: 2026-12-22
completed:
---
# BL-503 — Fix flaky test Reload_ACommandThatFails_SaysSoUntilTheNextReloadIsAskedFor in Snip.Fzf.Finder.UnitTests

## Goal

`Reload_ACommandThatFails_SaysSoUntilTheNextReloadIsAskedFor` passes every time under full machine load.

## Context

Added by BL-381. In BL-466's gate it failed in two whole fast runs (`dotnet test --filter "TestCategory!=Integration"`, other lanes at work) and passed eight runs of its project alone: `Assert.HasCount(1, commands.Requests)` finds 2 at FzfReloadsTests.cs line 80. The test presses ctrl-y once it sees `[Command failed: false]` and expects nothing under the cursor, so that `reload(list {})` does not run. The second command did run, which suggests, not yet confirmed, that the failure message is drawn before the old list has left the cursor. Find out whether that order is only the test's race or the finder's own, and what fzf 0.76.0 does, before changing either.

## Acceptance criteria

- [ ] The cause is recorded under Notes, and fixed in the finder if fzf 0.76.0 behaves differently, or in the test if only the test races.
- [ ] The test passes 50 runs in a row while a whole fast run goes on beside it.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7b74c025 1e299f05 afa6a2f6.
