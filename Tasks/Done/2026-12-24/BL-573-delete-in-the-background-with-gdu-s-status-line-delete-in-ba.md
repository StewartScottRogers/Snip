---
id: BL-573
title: Delete in the background with gdu's status line (delete-in-background) in snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-536]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Documentation/Planning/Decisions/ADR-0204-snip-disk-deletes-below-a-scanned-root-and-never-through-a-link.md, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingViewTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiSessionTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-573 — Delete in the background with gdu's status line (delete-in-background) in snip disk's terminal UI

## Goal

With `delete-in-background: true` in the config file, d and e delete while the listing keeps the keys, and a line above the footer counts the deletions, as in gdu 6.0.0.

## Context

Follows BL-536 (ADR-0204), where the setting still deletes with the "Deleting" box. Measured from the pinned gdu 6.0.0: the line reads ` Active background deletions: 1` in the footer's colours, takes the row above the footer away from the listing, and is updated every half second; q asks as during any deletion, with `2 deletions are still running.` and its own second sentence for more than one. gdu's internal/tui/background.go and status.go at v6.0.0 may be read (MIT). Several deletions can overlap: one item can lie in another being deleted, so the tree must not be asked to remove an item twice. No test may delete anything outside a temporary folder it made.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: the same items are deleted; only the box shown meanwhile differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests pin the status line, its colours and the listing's height with and without it, measured from the pinned gdu.
- Tests pin that the listing keeps the keys while an item is deleted, that a failed deletion shows its error, and the quit question for one and for several deletions.
- A test deletes an item and the directory that holds it at once, and the tree's totals are right afterwards.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.
- ADR-0204 no longer lists the setting as a known difference.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): the same items are deleted; only the box shown meanwhile differs.
