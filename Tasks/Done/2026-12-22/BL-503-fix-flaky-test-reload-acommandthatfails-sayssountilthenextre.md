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
completed: 2026-12-22
---
# BL-503 — Fix flaky test Reload_ACommandThatFails_SaysSoUntilTheNextReloadIsAskedFor in Snip.Fzf.Finder.UnitTests

## Goal

`Reload_ACommandThatFails_SaysSoUntilTheNextReloadIsAskedFor` passes every time under full machine load.

## Context

Added by BL-381. In BL-466's gate it failed in two whole fast runs (`dotnet test --filter "TestCategory!=Integration"`, other lanes at work) and passed eight runs of its project alone: `Assert.HasCount(1, commands.Requests)` finds 2 at FzfReloadsTests.cs line 80. The test presses ctrl-y once it sees `[Command failed: false]` and expects nothing under the cursor, so that `reload(list {})` does not run. The second command did run, which suggests, not yet confirmed, that the failure message is drawn before the old list has left the cursor. Find out whether that order is only the test's race or the finder's own, and what fzf 0.76.0 does, before changing either.

## Acceptance criteria

- [x] The cause is recorded under Notes, and fixed in the finder if fzf 0.76.0 behaves differently, or in the test if only the test races.
- [x] The test passes 50 runs in a row while a whole fast run goes on beside it.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Cause: only the test raced. `[Command failed: false]` can be drawn before the old items leave the list, and the test pressed ctrl-y as soon as it saw the message, so `reload(list {})` ran on an old item. 42ff89b4 fixed the test, which now waits for the empty list too; BL-466's failures came at about the time that landed.
- fzf 0.76.0 has the same order (measured on Linux on a pseudo-terminal, 2026-12-22): with 5 items it draws the message in one frame and erases the old items in a later one, in both runs looked at; with 300,000 items the list was cleared first in two of three runs and the message came first in one. So the finder stays as it is. Not measured: pressing a second key between those two frames of fzf.
- The test passed 50 of 50 runs in a row on 2026-12-22 (04:46 to 05:08) while whole fast runs went on beside it back to back, every one green.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7b74c025 1e299f05 afa6a2f6.
- 2026-12-22: Doing -> Done. The test's race was fixed by 42ff89b4; 50 of 50 runs pass beside whole fast runs, and fzf 0.76.0 draws the failure in the same order.
