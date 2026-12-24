---
id: BL-746
title: Delete and empty items whose name is not UTF-8 in snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-731]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-746 — Delete and empty items whose name is not UTF-8 in snip disk's terminal UI

## Goal

`d` and `e` in `snip disk`'s terminal UI delete and empty an item whose name, or a name above it, is not UTF-8 on Linux and macOS, as gdu 6.0.0 does.

## Context

BL-731 (ADR-0297) lists such items, and `DeletionTarget` refuses to delete or empty them (`BytesRefusal`), because .NET's file functions would act on the file named with U+FFFD instead. `UnixDeletionFiles` uses those functions, and its `ListNames` gives U+FFFD too, so deleting a directory that holds such a name fails with the directory not empty. `PathBytes.NullTerminated` gives the bytes for the C library. Every call that deletes asks `SideEffectGate` first (ADR-0213).

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: names that are not UTF-8 are rare, and snip refuses with a message and deletes nothing wrong. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- On Linux, a test deletes and one empties a file named `x` + `FF` beside one named `x` + `EF BF BD`, which is left as it was.
- On Linux, a test deletes a directory that holds both.
- A refused `SideEffectGate` call leaves the item there.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): names that are not UTF-8 are rare, and snip refuses with a message and deletes nothing wrong.
