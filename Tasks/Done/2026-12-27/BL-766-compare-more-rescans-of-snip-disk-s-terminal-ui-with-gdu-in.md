---
id: BL-766
title: Compare more rescans of snip disk's terminal UI with gdu in a pseudo-terminal
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Gdu, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-766 — Compare more rescans of snip disk's terminal UI with gdu in a pseudo-terminal

## Goal

`GduScreenDifferentialTests` compares the rescans of `r` that BL-538 compared by hand.

## Context

BL-533 (ADR-0310) compares one: a file added in a directory, and the totals above it. BL-538's notes list the others: the directory deleted; the root deleted; one of several roots changed, at `(multiple)` and inside it; an export opened with `-f`; `r` with a sort order, columns and an ignored row. The test itself changes the temporary tree (`GduScreens.WriteFile`), never a key. Which part a stopped rescan keeps still differs (BL-764): do not compare it. BL-598 may change the footer above an unreadable or deleted directory.

## Acceptance criteria

- [x] Each of those cases passes against the pinned gdu 6.0.0 on Windows, or names its known difference and task.

## Notes

- Added to `GduScreenDifferentialTests`: the root deleted; several roots at `(multiple)` and in one of them; an export with `-f`, of a tree on the disk and of one that is not; sort by name, the time and count columns and an ignored row (`I`). The deleted directory was already compared (`Listing_ScannedAgainAfterItsDirectoryIsGone_CountsItAsGdu`). The eight rescan tests passed against the pinned gdu 6.0.0 on Windows.
- One difference found: after `r`, an export that names its root by a relative path (only a hand-made one does) is listed under the absolute path. One line in `KnownDifferences.txt`, which `touches` was widened for; no task (ADR-0395).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 9edc29d8.
- 2026-12-27: Doing -> Done. snip disk's rescans are compared with gdu 6.0.0 in a pseudo-terminal: root gone, several roots, exports, sort, columns and an ignored row.
